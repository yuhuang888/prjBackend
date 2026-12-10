using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using prjBackend.Dtos.Post;
using prjBackend.Exceptions;
using prjBackend.Services;

namespace prjBackend.Controllers
{
    // 論壇 API
    // 瀏覽（文章列表、品牌、文章詳情、會員的文章列表）不需登入。
    // 發文、編輯、刪除、留言、上傳圖片需登入（[Authorize]），未登入或 JWT 無效時回傳 401；
    // 會員 Id 取自 JWT 的 Uid，並以此判斷是否為作者或留言者本人。
    [Route("api/posts")]
    [ApiController]
    public class PostController : ControllerBase
    {
        private readonly PostService _postService;

        public PostController(PostService postService)
        {
            _postService = postService;
        }

        // 目前登入會員的 Id，取自 JWT 的 Uid（JwtServices 產生 JWT 時寫入）
        // 僅用於 [Authorize] 的 API；Uid 缺少或格式錯誤時視為未登入
        private int CurrentUserId =>
            int.TryParse(User.FindFirst("Uid")?.Value, out int userId)
                ? userId
                : throw new UnauthorizedException("請先登入");

        // GET /api/posts?keyword=&carId=&brand=&category=&sort=&page=&pageSize=
        // 首頁最新討論：GET /api/posts?pageSize=3
        [HttpGet]
        public async Task<IActionResult> GetPosts([FromQuery] PostQuery query)
        {
            return Ok(await _postService.GetPostsAsync(query));
        }

        // GET /api/posts/brands：論壇品牌篩選的選項
        [HttpGet("brands")]
        public async Task<IActionResult> GetBrands()
        {
            return Ok(await _postService.GetBrandsAsync());
        }

        // GET /api/posts/{postId}：文章詳情＋兩層留言，找不到 → 404
        [HttpGet("{postId:int}")]
        public async Task<IActionResult> GetPostDetail(int postId)
        {
            return Ok(await _postService.GetPostDetailAsync(postId));
        }

        // GET /api/users/{userId}/posts：某位會員的文章（會員中心「我的文章」）
        // 開頭是 /，不接在 api/posts 後面
        [HttpGet("/api/users/{userId:int}/posts")]
        public async Task<IActionResult> GetUserPosts(int userId, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
        {
            return Ok(await _postService.GetUserPostsAsync(userId, page, pageSize));
        }

        // POST /api/posts：發文，回傳新文章的 Id
        [Authorize]
        [HttpPost]
        public async Task<IActionResult> CreatePost([FromBody] CreatePostRequest request)
        {
            int postId = await _postService.CreatePostAsync(CurrentUserId, request);
            return Ok(postId);
        }

        // PUT /api/posts/{postId}：編輯文章，限作者本人（否則 403）
        [Authorize]
        [HttpPut("{postId:int}")]
        public async Task<IActionResult> UpdatePost(int postId, [FromBody] CreatePostRequest request)
        {
            await _postService.UpdatePostAsync(postId, CurrentUserId, request);
            return NoContent();
        }

        // DELETE /api/posts/{postId}：刪除文章，連同所有留言；限作者本人（否則 403）
        [Authorize]
        [HttpDelete("{postId:int}")]
        public async Task<IActionResult> DeletePost(int postId)
        {
            await _postService.DeletePostAsync(postId, CurrentUserId);
            return NoContent();
        }

        // POST /api/posts/{postId}/comments：留言或回覆，回傳新留言的 Id
        [Authorize]
        [HttpPost("{postId:int}/comments")]
        public async Task<IActionResult> CreateComment(int postId, [FromBody] CreateCommentRequest request)
        {
            int commentId = await _postService.CreateCommentAsync(postId, CurrentUserId, request);
            return Ok(commentId);
        }

        // PUT /api/posts/{postId}/comments/{commentId}：編輯留言，只能改內容；限留言者本人（否則 403）
        [Authorize]
        [HttpPut("{postId:int}/comments/{commentId:int}")]
        public async Task<IActionResult> UpdateComment(int postId, int commentId, [FromBody] UpdateCommentRequest request)
        {
            await _postService.UpdateCommentAsync(postId, commentId, CurrentUserId, request);
            return NoContent();
        }

        // DELETE /api/posts/{postId}/comments/{commentId}：刪除留言，連同回覆；限留言者本人（否則 403）
        [Authorize]
        [HttpDelete("{postId:int}/comments/{commentId:int}")]
        public async Task<IActionResult> DeleteComment(int postId, int commentId)
        {
            await _postService.DeleteCommentAsync(postId, commentId, CurrentUserId);
            return NoContent();
        }

        // POST /api/posts/images：CKEditor 上傳圖片
        // 參數名稱必須叫 upload（CKEditor 的表單欄位名稱固定是 upload）
        // 回應照 CKEditor 的格式：成功 { url }，失敗 { error: { message } }
        [Authorize]
        [HttpPost("images")]
        public async Task<IActionResult> UploadImage(IFormFile? upload, CancellationToken ct)
        {
            try
            {
                string url = await _postService.UploadImageAsync(upload, ct);
                return Ok(new { url });
            }
            catch (BadRequestException ex)
            {
                return BadRequest(new { error = new { message = ex.Message } });
            }
        }
    }
}
