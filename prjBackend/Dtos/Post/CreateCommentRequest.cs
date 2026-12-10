using System.ComponentModel.DataAnnotations;

namespace prjBackend.Dtos.Post
{
    // 留言或回覆；ParentId 不填是留言，填了是回覆
    public class CreateCommentRequest
    {
        [Required]
        [MaxLength(1000)]
        public string Content { get; set; } = string.Empty;

        public int? ParentId { get; set; }
    }
}
