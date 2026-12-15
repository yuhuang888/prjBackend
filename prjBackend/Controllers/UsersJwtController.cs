using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using prjBackend.Data;
using prjBackend.Data.Entities;
using prjBackend.Dtos.UserDto;
using prjBackend.Services;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;

namespace prjBackend.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class UsersJwtController : ControllerBase
    {
        private readonly UserJwtServices _userJwtServices;
        private readonly AppDbContext _db;

        public UsersJwtController(AppDbContext db, UserJwtServices userJwtServices)
        {
            _db = db;
            _userJwtServices = userJwtServices;
        }

        // 登入
        // api/Users/login
        [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("member-auth")]
        [HttpPost("login")]
        public IActionResult Login(LoginDto param)
        {
            var result = _userJwtServices.Login(param);

            if (result == null)
                return NotFound("帳號或密碼錯誤");

            return Ok(result);
        }

        // 第三方google 登入 POST /api/UsersJwt/google
        [HttpPost("google")]
        public async Task<IActionResult> GoogleLogin(GoogleLoginDto param)
        {
            var payload = await _userJwtServices.VerifyGoogleCredentialAsync(param.Credential);

            if (payload == null)
                return BadRequest("Google 登入失敗");

            // 在這裡可以根據 payload 中的資訊來處理 Google 登入邏輯
            // 例如：查找或創建對應的使用者記錄POST /api/UsersJwt/google

            if (!payload.EmailVerified || string.IsNullOrWhiteSpace(payload.Email))
                return BadRequest("Google 帳號缺少已驗證的 Email。");

            var (member, _) = await _userJwtServices.GetOrCreateGoogleUserAsync(payload);

            if (member == null)
                return Conflict("這個 Email 已經註冊過好車行，請先登入原帳號再綁定 Google。");

            return Ok(_userJwtServices.CreateLoginResult(member));
        }

        // 新增會員（註冊）：POST /api/Users
        [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("member-auth")]
        [HttpPost]
        public async Task<IActionResult> Create(UserDto param)
        {
            if (!MemberPasswords.IsValid(param.Password)) return BadRequest(MemberPasswords.Error);
            var user = await _userJwtServices.Create(param);

            return Ok("會員註冊成功");
        }


        // 查詢單一會員：GET /api/Users/1
        [Authorize]
        [HttpGet("me")]
        public async Task<IActionResult> GetUid()
        {           
            var user = await _userJwtServices.GetUser();

            if (user == null)
            {
                return NotFound(new { message = "找不到會員" });
            }

            return Ok(user);
        }


        // 修改會員：PUT /api/Users/1（送出完整四個欄位）
        [Authorize]
        [HttpPut("Edit")]
        public async Task<IActionResult> Edit(UserDto param)
        {
            var user = await _userJwtServices.Edit(param);

            return Ok("會員資料修改成功");
        }
    }
}
