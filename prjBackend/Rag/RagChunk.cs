namespace prjBackend.Rag;

// 切分後的一段資料。FAQ、分店、論壇切完統一都轉成這個格式

public record RagChunk
{
    public required string Id { get; init; }          // 唯一編號，例如 forum:3#1
    public required string SourceType { get; init; }  // faq、分店、論壇
    public required string SourceId { get; init; }    // 原始資料的編號，例如 3 或 線上議價.md
    public required string Title { get; init; }       // 顯示用標題
    public string? Url { get; init; }                 // 連結，FAQ 和分店沒有就是 null
    public string? CarBrand { get; init; }            // 品牌，只有論壇有
    public string? CarModel { get; init; }            // 車型，只有論壇有
    public required string Content { get; init; }     // 拿去轉向量的完整文字（含前綴）
    public required string ContentHash { get; init; } // 內容的指紋，判斷要不要重轉向量
}
