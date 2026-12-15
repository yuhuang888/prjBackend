using Microsoft.Data.SqlTypes;
using Microsoft.EntityFrameworkCore;

namespace prjBackend.Rag
{
    // 建立索引：切分 → 比對 hash → 只把有變的轉向量 → 存進 RagChunks。
    public class RagIndexer
    {
        private readonly FaqChunker _faq;
        private readonly BranchChunker _branch;
        private readonly ForumChunker _forum;
        private readonly RagEmbedder _embedder;
        private readonly RagDbContext _db;
        private readonly string _model;

        public RagIndexer(FaqChunker faq, BranchChunker branch, ForumChunker forum,RagEmbedder embedder, RagDbContext db, IConfiguration config)
        {
            _faq = faq;
            _branch = branch;
            _forum = forum;
            _embedder = embedder;
            _db = db;
            _model = config["Ollama:EmbeddingModel"] ?? "bge-m3";
        }

        public async Task<RagIndexResult> SyncAsync()
        {
            // 1. 切分三種來源
            var chunks = new List<RagChunk>();
            chunks.AddRange(await _faq.ChunkAsync());
            chunks.AddRange(await _branch.ChunkAsync());
            chunks.AddRange(await _forum.ChunkAsync());

            // 2. 讀資料庫裡已經有的：只讀 Id、Hash、模型，不讀向量
            var existing = await _db.RagChunks
                .AsNoTracking()
                .Select(e => new { e.Id, e.ContentHash, e.EmbeddingModel })
                .ToDictionaryAsync(e => e.Id);

            // 3. 找出要重轉的：新的、內容變了、或換了模型
            var changed = new List<RagChunk>();
            foreach (var c in chunks)
            {
                // 資料庫裡沒有這個 Id → 新的
                if (!existing.ContainsKey(c.Id))
                {
                    changed.Add(c);
                    continue;
                }

                // 資料庫裡有 → 取出來比 Hash 和模型
                var old = existing[c.Id];
                if (old.ContentHash != c.ContentHash || old.EmbeddingModel != _model)
                {
                    changed.Add(c);
                }
            }

            // 4. 找出要資料庫有，但這次切分沒有就刪除
            var currentIds = chunks.Select(c => c.Id).ToHashSet();
            var removedIds = existing.Keys.Where(id => !currentIds.Contains(id)).ToList();

            // 5. 轉向量
            var vectors = await _embedder.EmbedChunksAsync(changed);

            // 6. 刪掉舊的、加入新的，包在交易裡：要嘛全部成功，要嘛全部不變
            var idsToDelete = removedIds.Concat(changed.Select(c => c.Id)).ToList();

            await using var transaction = await _db.Database.BeginTransactionAsync();

            await _db.RagChunks
                .Where(e => idsToDelete.Contains(e.Id))
                .ExecuteDeleteAsync();

            _db.RagChunks.AddRange(vectors.Select(v => new RagChunkEntity
            {
                Id = v.Chunk.Id,
                SourceType = v.Chunk.SourceType,
                SourceId = v.Chunk.SourceId,
                Title = v.Chunk.Title,
                Url = v.Chunk.Url,
                CarBrand = v.Chunk.CarBrand,
                CarModel = v.Chunk.CarModel,
                Content = v.Chunk.Content,
                ContentHash = v.Chunk.ContentHash,
                Embedding = new SqlVector<float>(v.Vector),
                EmbeddingModel = _model,
                UpdatedAt = DateTime.UtcNow
            }));
            await _db.SaveChangesAsync();

            await transaction.CommitAsync();

            return new RagIndexResult(chunks.Count, changed.Count, chunks.Count - changed.Count, removedIds.Count);
        }
    }

    //這次同步的結果
    public record RagIndexResult(int Total, int Embedded, int Skipped, int Removed);
}