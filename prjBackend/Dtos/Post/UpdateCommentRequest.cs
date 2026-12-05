using System.ComponentModel.DataAnnotations;

namespace prjBackend.Dtos.Post
{
    // 編輯留言：只能改內容
    public class UpdateCommentRequest
    {
        // 目前沒有登入機制：由前端帶入會員 Id，用來確認是不是留言者本人
        [Range(1, int.MaxValue, ErrorMessage = "請帶入會員 Id")]
        public int UserId { get; set; }

        [Required]
        [MaxLength(1000)]
        public string Content { get; set; } = string.Empty;
    }
}
