using Microsoft.Data.SqlTypes;
using Microsoft.EntityFrameworkCore;

namespace prjBackend.Rag
{
    // 檢索：問題轉向量找最相似的段落按照門檻篩選。
    public class RagSearcher
    {
        private readonly RagEmbedder _embedder;
        private readonly RagDbContext _db;
        private readonly double _officialThreshold;
        private readonly double _forumThreshold;

        public RagSearcher(RagEmbedder embedder, RagDbContext db, IConfiguration config)
        {
            _embedder = embedder;
            _db = db;
            _officialThreshold = config.GetValue("Rag:OfficialThreshold", 0.5);
            _forumThreshold = config.GetValue("Rag:ForumThreshold", 0.5);
        }

        public async Task<List<RagSearchHit>> SearchAsync(string question, int topK = 5)
        {
            // 1. 問題轉向量
            float[] vector = await _embedder.EmbedTextAsync(question);
            var queryVector = new SqlVector<float>(vector);

            // 2. 門檻是相似度，SQL 算的是距離：距離 = 1 - 相似度
            double officialMaxDistance = 1 - _officialThreshold;
            double forumMaxDistance = 1 - _forumThreshold;

            // 3. 算距離、依來源套門檻、由近到遠取前 topK 筆
            var rows = await _db.RagChunks
                .AsNoTracking()
                .Select(e => new
                {
                    e.Id,
                    e.SourceType,
                    e.Title,
                    e.Url,
                    e.Content,
                    Distance = EF.Functions.VectorDistance("cosine", e.Embedding, queryVector)//使用餘弦相似
                })
                .Where(e => (e.SourceType == "forum" && e.Distance <= forumMaxDistance)
                         || (e.SourceType != "forum" && e.Distance <= officialMaxDistance))
                .OrderBy(e => e.Distance)
                .Take(topK)
                .ToListAsync();

            // 4. 距離換回相似度，交給後面的步驟
            return rows
                .Select(r => new RagSearchHit(r.Id, r.SourceType, r.Title, r.Url, r.Content, 1 - r.Distance))
                .ToList();
        }
    }

    /// <summary>一筆搜尋結果。Similarity 越接近 1 越相關。</summary>
    public record RagSearchHit(string Id, string SourceType, string Title, string? Url, string Content, double Similarity);
}