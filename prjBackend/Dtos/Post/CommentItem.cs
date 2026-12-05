namespace prjBackend.Dtos.Post
{
    // 留言；第一層留言的 Replies 放回覆（只有兩層）
    public class CommentItem
    {
        public int Id { get; set; }
        public int? ParentId { get; set; }
        public string Content { get; set; } = string.Empty;   // 純文字，前端用 {{ }} 顯示，不可以用 v-html
        public DateTime CreatedAt { get; set; }               // UTC
        public int AuthorId { get; set; }
        public string AuthorName { get; set; } = string.Empty;
        public List<CommentItem> Replies { get; set; } = new();
    }
}
