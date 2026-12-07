using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using prjBackend.Data;
using prjBackend.Dtos.UserDto;

namespace prjBackend.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class UserPwResetController : ControllerBase
    {
        private readonly AppDbContext _db;
        private readonly EmailController _emailController;
        private readonly IWebHostEnvironment _environment;

        public UserPwResetController(
            AppDbContext db,
            EmailController emailController,
            IWebHostEnvironment environment)
        {
            _db = db;
            _emailController = emailController;
            _environment = environment;
        }

        [HttpPost("forgot-password")]
        public async Task<IActionResult> ForgotPassword(
            ForgotPwDto param,
            CancellationToken cancellationToken)
        {
            // 無身分驗證的版本僅供開發測試
            if (!_environment.IsDevelopment())
            {
                return NotFound();
            }

            // 查詢會員
            var user = await _db.Users.FirstOrDefaultAsync(
                u => u.Email == param.Email,
                cancellationToken);

            // 如果會員存在，就寄送密碼重設信件
            if (user != null)
            {
                // 建立前端密碼重設網址
                var resetUrl = QueryHelpers.AddQueryString(
                    "http://localhost:5173/reset-password",
                    "email",
                    user.Email);

                // 寄送信件
                await _emailController.SendPasswordResetAsync(
                    user.Email,
                    resetUrl,
                    cancellationToken);
            }

            return Ok("若此信箱已註冊，將收到密碼重設信件");


        }
        // 重設密碼：更新資料庫
        // POST: api/UserPwReset/reset-password

        [HttpPost("reset-password")]
        public async Task<IActionResult> ResetPassword(
            ResetPwDto param,
            CancellationToken cancellationToken)
        {
            // 無身分驗證的版本僅供開發測試
            if (!_environment.IsDevelopment())
            {
                return NotFound();
            }

            // 判斷兩次密碼是否一致
            if (param.NewPassword != param.ConfirmPassword)
            {
                return BadRequest("兩次輸入的密碼不一致");
            }

            // 查詢會員
            var user = await _db.Users.FirstOrDefaultAsync(
                u => u.Email == param.Email,
                cancellationToken);

            if (user == null)
            {
                return NotFound("查無此會員");
            }

            // 修改會員密碼（明碼）
            user.Password = param.NewPassword;

            // 儲存至資料庫
            await _db.SaveChangesAsync(cancellationToken);

            return Ok("密碼重設成功");
        }
    }
}
