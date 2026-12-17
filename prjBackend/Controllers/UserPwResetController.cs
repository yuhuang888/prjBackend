using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using prjBackend.Data;
using prjBackend.Dtos.UserDto;
using prjBackend.Services;

namespace prjBackend.Controllers;

[Route("api/[controller]")]
[ApiController]
[EnableRateLimiting("member-auth")]
public class UserPwResetController(AppDbContext db, PasswordResetEmail mail,
    PasswordResetTokens tokens, IConfiguration config, IWebHostEnvironment environment,
    ILogger<UserPwResetController> logger) : ControllerBase
{
    [HttpPost("forgot-password")]
    public async Task<IActionResult> ForgotPassword(ForgotPwDto param, CancellationToken ct)
    {
        var page = config["PasswordReset:Url"]
            ?? (environment.IsDevelopment() ? "http://localhost:5173/reset-password" : null);
        if (!Uri.TryCreate(page, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttps &&
                !(environment.IsDevelopment() && uri.IsLoopback && uri.Scheme == Uri.UriSchemeHttp)))
        {
            logger.LogError("請設定 PasswordReset:Url 為前端重設密碼頁的 HTTPS 網址。");
            return StatusCode(503, "密碼重設服務暫時無法使用");
        }

        var user = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Email == param.Email, ct);
        if (user != null)
        {
            var url = QueryHelpers.AddQueryString(page, "email", user.Email);
            url = QueryHelpers.AddQueryString(url, "token", tokens.Issue(user));
            try { await mail.SendAsync(user.Email, url, ct); }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // 避免回應透露會員是否存在，亦不記錄收件地址或權杖。
                logger.LogError("密碼重設信寄送失敗，錯誤類型 {Type}", ex.GetType().Name);
            }
        }
        return Ok("若此信箱已註冊，將收到密碼重設信件");
    }

    [HttpPost("reset-password")]
    public async Task<IActionResult> ResetPassword(ResetPwDto param, CancellationToken ct)
    {
        const string invalid = "重設連結無效或已過期，請重新申請";
        if (param.NewPassword != param.ConfirmPassword) return BadRequest("兩次輸入的密碼不一致");
        if (!MemberPasswords.IsValid(param.NewPassword)) return BadRequest(MemberPasswords.Error);

        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == param.Email, ct);
        if (user == null || !tokens.Verify(user, param.Token)) return BadRequest(invalid);

        user.Password = MemberPasswords.Hash(param.NewPassword);
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException) { return BadRequest(invalid); }
        return Ok("密碼重設成功");
    }
}
