using System;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using prjBackend.Data.Entities;
using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using Microsoft.IdentityModel.Tokens;

namespace prjBackend.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(AuthenticationSchemes = MemberShipController.Scheme)]
public sealed class MemberShipController : ControllerBase
{
    public const string Scheme = "MemberBearer";
    private const int AccessTokenLifetimeSeconds = 30 * 60;

    private string CreateJwt(User user)
    {
        var encodedKey = _configuration["Jwt:Key"]
            ?? throw new InvalidOperationException("缺少 Jwt:Key 設定。");

        var issuer = _configuration["Jwt:Issuer"]
            ?? throw new InvalidOperationException("缺少 Jwt:Issuer 設定。");

        var audience = _configuration["Jwt:Audience"]
            ?? throw new InvalidOperationException("缺少 Jwt:Audience 設定。");

        var signingKey = new SymmetricSecurityKey(
            Convert.FromBase64String(encodedKey));

        var now = DateTime.UtcNow;

        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: new[]
            {
            new Claim(
                JwtRegisteredClaimNames.Sub,
                user.Id.ToString(CultureInfo.InvariantCulture)),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N"))
            },
            notBefore: now,
            expires: now.AddSeconds(AccessTokenLifetimeSeconds),
            signingCredentials: new SigningCredentials(
                signingKey,
                SecurityAlgorithms.HmacSha256));

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private readonly DbContext _db;
    private readonly IPasswordHasher<User> _hasher;
    private readonly IConfiguration _configuration;

    public MemberShipController(
        DbContext db, IPasswordHasher<User> hasher, IConfiguration configuration)
    {
        _db = db;
        _hasher = hasher;
        _configuration = configuration;
    }

    [AllowAnonymous]
    [EnableRateLimiting("member-auth")]
    [HttpPost("register")]
    public async Task<ActionResult<MemberProfile>> Register(RegisterRequest request, CancellationToken ct)
    {
        var roleId = _configuration.GetValue<int>("Membership:MemberRoleId");
        if (roleId <= 0 || !await _db.Set<Role>().AnyAsync(role => role.Id == roleId, ct))
            return Problem("請設定有效的一般會員角色。");

        var user = new User
        {
            Email = NormalizeEmail(request.Email),
            Name = request.Name.Trim(),
            Phone = TrimOptional(request.Phone),
            RoleId = roleId,
            AuthProvider = "Local",
            CreatedAt = DateTime.UtcNow
        };
        user.Password = _hasher.HashPassword(user, request.Password);
        _db.Set<User>().Add(user);

        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            return Conflict(new { message = "Email 已註冊。" });
        }

        return CreatedAtAction(nameof(Me), ToProfile(user));
    }

    [AllowAnonymous]
    [EnableRateLimiting("member-auth")]
    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequest request, CancellationToken ct)
    {
        var email = NormalizeEmail(request.Email);
        var user = await _db.Set<User>().SingleOrDefaultAsync(u => u.Email == email, ct);
        if (user == null)
            return InvalidLogin();

        var verification = VerifyPassword(user, request.Password);
        if (verification == PasswordVerificationResult.Failed)
            return InvalidLogin();

        if (verification == PasswordVerificationResult.SuccessRehashNeeded)
        {
            var oldHash = user.Password;
            var newHash = _hasher.HashPassword(user, request.Password);
            var updated = await _db.Set<User>()
                .Where(u => u.Id == user.Id && u.Password == oldHash)
                .ExecuteUpdateAsync(update => update.SetProperty(u => u.Password, newHash), ct);
            if (updated == 0)
                return InvalidLogin();
        }

        user.LastLoginAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);

        return Ok(new
        {
            tokenType = "Bearer",
            accessToken = CreateJwt(user),
            expiresIn = AccessTokenLifetimeSeconds
        });
    }

    [AllowAnonymous]
    [EnableRateLimiting("member-auth")]
    [HttpPost("forgot-password")]
    public async Task<IActionResult> ForgotPassword(
        ForgotPasswordRequest request, [FromServices] MemberPasswordReset passwordReset, CancellationToken ct)
    {
        if (!passwordReset.IsConfigured)
            return Problem("密碼重設服務尚未設定。", statusCode: 503);

        var email = NormalizeEmail(request.Email);
        var member = await PasswordResetMembers().SingleOrDefaultAsync(u => u.Email == email, ct);
        if (member is not null)
            passwordReset.QueueEmail(member);

        return Ok(new { message = "若此 Email 可重設密碼，系統將寄出重設連結。" });
    }

    [AllowAnonymous]
    [EnableRateLimiting("member-auth")]
    [HttpPost("reset-password")]
    public async Task<IActionResult> ResetPassword(
        ResetPasswordRequest request, [FromServices] MemberPasswordReset passwordReset, CancellationToken ct)
    {
        var ticket = passwordReset.ReadToken(request.Token);
        if (ticket is null)
            return InvalidResetToken();

        var member = await PasswordResetMembers().SingleOrDefaultAsync(u => u.Id == ticket.UserId, ct);
        if (member is null || !ticket.Matches(member))
            return InvalidResetToken();

        var oldHash = member.Password;
        var email = member.Email;
        var newHash = _hasher.HashPassword(member, request.NewPassword);
        var updated = await PasswordResetMembers()
            .Where(u => u.Id == member.Id && u.Email == email && u.Password == oldHash)
            .ExecuteUpdateAsync(update => update.SetProperty(u => u.Password, newHash), ct);

        return updated == 1 ? NoContent() : InvalidResetToken();
    }

    private IQueryable<User> PasswordResetMembers()
    {
        var roleId = _configuration.GetValue<int>("Membership:MemberRoleId");
        return _db.Set<User>().AsNoTracking().Where(u =>
            roleId > 0 && u.RoleId == roleId && u.Password != null && u.Password != ""
            && (u.AuthProvider == "Local" || u.AuthProvider == null || u.AuthProvider.Trim() == ""));
    }

    private IActionResult InvalidResetToken() =>
        BadRequest(new { message = "重設連結無效或已失效，請重新申請。" });

    [HttpGet("me")]
    public async Task<ActionResult<MemberProfile>> Me(CancellationToken ct)
    {
        var user = await FindCurrentMember(ct);
        if (user == null)
            return Unauthorized();

        return Ok(ToProfile(user));
    }

    [HttpPut("me")]
    public async Task<ActionResult<MemberProfile>> UpdateMe(ProfileRequest request, CancellationToken ct)
    {
        var user = await FindCurrentMember(ct);
        if (user == null)
            return Unauthorized();

        user.Name = request.Name.Trim();
        user.Phone = TrimOptional(request.Phone);
        user.Address = TrimOptional(request.Address);

        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict(new { message = "會員資料已變更，請重新登入。" });
        }

        return Ok(ToProfile(user));
    }

    [EnableRateLimiting("member-auth")]
    [HttpDelete("me")]
    public async Task<IActionResult> DeleteMe([FromBody] DeleteMemberRequest request, CancellationToken ct)
    {
        var user = await FindCurrentMember(ct);
        if (user == null)
            return Unauthorized();

        if (VerifyPassword(user, request.Password) == PasswordVerificationResult.Failed)
            return BadRequest(new { message = "請輸入正確的目前密碼。" });

        int deleted;
        try
        {
            deleted = await _db.Set<User>()
                .Where(u => u.Id == user.Id && u.Password == user.Password
                    && !u.CarPostComments.Any() && !u.CarPosts.Any() && !u.Offers.Any()
                    && !u.Orders.Any() && !u.Reservations.Any() && !u.SalesRecords.Any()
                    && !u.TradeInRequests.Any() && !u.UserFavorites.Any())
                .ExecuteDeleteAsync(ct);
        }
        catch (SqlException ex) when (ex.Number == 547)
        {
            return Conflict(new { message = "帳號仍有關聯資料，無法刪除。" });
        }

        if (deleted == 0)
            return Conflict(new { message = "帳號仍有關聯資料，或帳號狀態已變更。" });

        return NoContent();
    }

    private async Task<User?> FindCurrentMember(CancellationToken ct)
    {
        var subject = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;

        if (!int.TryParse(subject, NumberStyles.None, CultureInfo.InvariantCulture, out var id))
            return null;

        return await _db.Set<User>().SingleOrDefaultAsync(u => u.Id == id, ct);
    }

    private PasswordVerificationResult VerifyPassword(User user, string suppliedPassword)
    {
        var isExternalAccount = !string.IsNullOrWhiteSpace(user.AuthProvider)
            && !string.Equals(user.AuthProvider, "Local", StringComparison.OrdinalIgnoreCase);
        if (isExternalAccount || string.IsNullOrEmpty(user.Password))
            return PasswordVerificationResult.Failed;

        try
        {
            return _hasher.VerifyHashedPassword(user, user.Password, suppliedPassword);
        }
        catch (FormatException)
        {
            return PasswordVerificationResult.Failed;
        }
    }

    private IActionResult InvalidLogin() =>
        Unauthorized(new { message = "Email 或密碼錯誤。" });

    private static string NormalizeEmail(string value) => value.Trim().ToLowerInvariant();

    private static string? TrimOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static MemberProfile ToProfile(User user) =>
        new(user.Id, user.Email, user.Name, user.Phone, user.Address, user.CreatedAt, user.LastLoginAt);
}

public sealed record RegisterRequest(
    [Required, EmailAddress, StringLength(255)] string Email,
    [Required, StringLength(128, MinimumLength = 12)] string Password,
    [Required, StringLength(100)] string Name,
    [StringLength(20)] string? Phone);

public sealed record LoginRequest(
    [Required, EmailAddress, StringLength(255)] string Email,
    [Required, StringLength(128)] string Password);



public sealed record ProfileRequest(
    [Required, StringLength(100)] string Name,
    [StringLength(20)] string? Phone,
    [StringLength(255)] string? Address);

public sealed record DeleteMemberRequest([Required, StringLength(128)] string Password);

public sealed record ForgotPasswordRequest(
    [Required, EmailAddress, StringLength(255)] string Email);

public sealed record ResetPasswordRequest(
    [Required, StringLength(4096)] string Token,
    [Required, StringLength(128, MinimumLength = 12)] string NewPassword);

public sealed record MemberProfile(
    int Id, string Email, string Name, string? Phone, string? Address,
    DateTime CreatedAt, DateTime? LastLoginAt);
