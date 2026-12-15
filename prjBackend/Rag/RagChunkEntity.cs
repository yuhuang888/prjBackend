using Microsoft.Data.SqlTypes;

namespace prjBackend.Rag
{
    // 對應資料庫的 RagChunks：一段文字 + 向量。
    public class RagChunkEntity
    {
        public string Id { get; set; } = null!;
        public string SourceType { get; set; } = null!;
        public string SourceId { get; set; } = null!;
        public string Title { get; set; } = null!;
        public string? Url { get; set; }
        public string? CarBrand { get; set; }
        public string? CarModel { get; set; }
        public string Content { get; set; } = null!;
        public string ContentHash { get; set; } = null!;
        public SqlVector<float> Embedding { get; set; }
        public string EmbeddingModel { get; set; } = null!;
        public DateTime UpdatedAt { get; set; }
    }
}