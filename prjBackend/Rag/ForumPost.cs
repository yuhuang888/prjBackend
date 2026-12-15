namespace prjBackend.Rag
{
    //文章
    public record ForumPost(
        int Id,
        string Brand,
        string Model,
        string Title,
        string Content,      //還是 HTML
        string Category,     //Question、Review、Discussion、Maintenance
        DateTime CreatedAt,
        List<ForumComment> Comments);

    //留言
    public record ForumComment(
        int Id,
        int PostId,
        string Content,
        int? ParentId,       // 回覆哪一則留言；null 表示直接回覆文章
        DateTime CreatedAt);
}