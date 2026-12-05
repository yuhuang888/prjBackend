using Microsoft.AspNetCore.Mvc;
using prjBackend.Dtos.Post;
using prjBackend.Exceptions;
using prjBackend.Services;

namespace prjBackend.Controllers
{
    // 論壇 API
    // 目前沒有登入機制，所有 API 都可以直接呼叫；需要會員的動作由前端帶入 userId：
    //   發文、編輯文章、留言、編輯留言 → 放在 JSON 的 userId
    //   刪除文章、刪除留言             → 放在網址的 ?userId=
    // 之後做 JWT 時，把 userId 改成從 JWT 取得，並加上 [Authorize]
    [Route("api/posts")]
    [ApiController]
    public class PostController : ControllerBase
    {
        private readonly PostService _postService;

        public PostController(PostService postService)
        {
            _postService = postService;
        }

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
        [HttpPost]
        public async Task<IActionResult> CreatePost([FromBody] CreatePostRequest request)
        {
            int postId = await _postService.CreatePostAsync(request);
            return Ok(postId);
        }

        // PUT /api/posts/{postId}：編輯，userId 必須是作者（否則 403）
        [HttpPut("{postId:int}")]
        public async Task<IActionResult> UpdatePost(int postId, [FromBody] CreatePostRequest request)
        {
            await _postService.UpdatePostAsync(postId, request);
            return NoContent();
        }

        // DELETE /api/posts/{postId}?userId=：刪除文章，連同所有留言；userId 必須是作者（否則 403）
        [HttpDelete("{postId:int}")]
        public async Task<IActionResult> DeletePost(int postId, [FromQuery] int userId)
        {
            await _postService.DeletePostAsync(postId, userId);
            return NoContent();
        }

        // POST /api/posts/{postId}/comments：留言或回覆，回傳新留言的 Id
        [HttpPost("{postId:int}/comments")]
        public async Task<IActionResult> CreateComment(int postId, [FromBody] CreateCommentRequest request)
        {
            int commentId = await _postService.CreateCommentAsync(postId, request);
            return Ok(commentId);
        }

        // PUT /api/posts/{postId}/comments/{commentId}：編輯留言，只能改內容；userId 必須是留言者（否則 403）
        [HttpPut("{postId:int}/comments/{commentId:int}")]
        public async Task<IActionResult> UpdateComment(int postId, int commentId, [FromBody] UpdateCommentRequest request)
        {
            await _postService.UpdateCommentAsync(postId, commentId, request);
            return NoContent();
        }

        // DELETE /api/posts/{postId}/comments/{commentId}?userId=：刪除留言，連同回覆；userId 必須是留言者（否則 403）
        [HttpDelete("{postId:int}/comments/{commentId:int}")]
        public async Task<IActionResult> DeleteComment(int postId, int commentId, [FromQuery] int userId)
        {
            await _postService.DeleteCommentAsync(postId, commentId, userId);
            return NoContent();
        }

        // POST /api/posts/images：CKEditor 上傳圖片
        // 參數名稱必須叫 upload（CKEditor 的表單欄位名稱固定是 upload）
        // 回應照 CKEditor 的格式：成功 { url }，失敗 { error: { message } }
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
