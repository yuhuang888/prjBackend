namespace prjBackend.Dtos.Post
{
    // 文章詳情＋兩層留言
    public class PostDetail
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;   // 已過濾的 HTML，前端用 v-html 顯示
        public string Category { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }               // UTC
        public int AuthorId { get; set; }                     // 前端比對目前使用者，決定是否顯示編輯／刪除
        public string AuthorName { get; set; } = string.Empty;

        // 關聯車輛：側欄的車輛卡片直接使用，不用再另外呼叫車輛 API
        public int CarId { get; set; }
        public string CarName { get; set; } = string.Empty;
        public string? CarImageUrl { get; set; }              // 主圖；沒有圖片時為 null
        public decimal CarPrice { get; set; }                 // 售價（SellingPrice），不含 CostPrice
        public string CarStatus { get; set; } = string.Empty;

        public List<CommentItem> Comments { get; set; } = new();
    }
}
