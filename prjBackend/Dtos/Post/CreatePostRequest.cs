using System.ComponentModel.DataAnnotations;
using prjBackend.Data.Constants;

namespace prjBackend.Dtos.Post
{
    // 發文與編輯文章共用
    public class CreatePostRequest
    {
        // 目前沒有登入機制：由前端帶入發文的會員 Id
        // 編輯時用來確認是不是作者本人
        [Range(1, int.MaxValue, ErrorMessage = "請帶入會員 Id")]
        public int UserId { get; set; }

        // CarPosts.CarId 不可為 null：一定要選關聯車輛
        [Range(1, int.MaxValue, ErrorMessage = "請選擇關聯車輛")]
        public int CarId { get; set; }

        [Required]
        [MaxLength(50)]   // 同 CarPosts.Title
        public string Title { get; set; } = string.Empty;

        [Required]
        [MaxLength(20000)]   // 含 HTML 標籤
        public string Content { get; set; } = string.Empty;

        [Required]
        [AllowedValues(PostCategory.Question, PostCategory.Review, PostCategory.Discussion, PostCategory.Maintenance, ErrorMessage = "分類不正確")]
        public string Category { get; set; } = string.Empty;
    }
}
