using System.ComponentModel.DataAnnotations;

namespace prjBackend.Dtos.Post
{
    // 留言或回覆；ParentId 不填是留言，填了是回覆
    public class CreateCommentRequest
    {
        // 目前沒有登入機制：由前端帶入留言的會員 Id
        [Range(1, int.MaxValue, ErrorMessage = "請帶入會員 Id")]
        public int UserId { get; set; }

        [Required]
        [MaxLength(1000)]
        public string Content { get; set; } = string.Empty;

        public int? ParentId { get; set; }
    }
}
