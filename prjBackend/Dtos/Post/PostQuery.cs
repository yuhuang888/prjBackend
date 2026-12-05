using System.ComponentModel.DataAnnotations;

namespace prjBackend.Dtos.Post
{
    // GET /api/posts 的查詢條件
    public class PostQuery
    {
        [MaxLength(50)]
        public string? Keyword { get; set; }      // 比對標題或車名（品牌 車型）
        public int? CarId { get; set; }
        [MaxLength(50)]
        public string? Brand { get; set; }        // 關聯車輛的品牌（完全相符）
        public string? Category { get; set; }
        [AllowedValues("newest", "comments", null)]
        public string? Sort { get; set; } = "newest";   // newest 最新發表（預設）、comments 留言最多
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 20;   // 最大 50
    }
}
