using System.ComponentModel.DataAnnotations;

namespace prjBackend.Dtos.Post
{
    // 編輯留言：只能改內容
    public class UpdateCommentRequest
    {
        [Required]
        [MaxLength(1000)]
        public string Content { get; set; } = string.Empty;
    }
}
