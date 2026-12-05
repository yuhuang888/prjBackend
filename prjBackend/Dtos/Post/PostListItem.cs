namespace prjBackend.Dtos.Post
{
    // 文章列表的一筆（列表、我的文章、首頁最新討論共用）
    public class PostListItem
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }   // UTC
        public string AuthorName { get; set; } = string.Empty;
        public int CarId { get; set; }            // 這個專案的文章一定有關聯車輛
        public string CarName { get; set; } = string.Empty;   // 品牌 車型
        public int CommentCount { get; set; }
    }
}
