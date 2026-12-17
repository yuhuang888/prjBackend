using Microsoft.AspNetCore.DataProtection;
using prjBackend.Data.Entities;
using System.Security.Cryptography;
using System.Text;

namespace prjBackend.Services;

public sealed class PasswordResetTokens(IDataProtectionProvider provider)
{
    public const int Minutes = 15;

    // 密碼或信箱變更後，原連結便無法解開。
    private ITimeLimitedDataProtector For(User user) =>
        provider.CreateProtector("Member.PasswordReset.v1", user.Id.ToString(), user.Email,
            Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(user.Password))))
            .ToTimeLimitedDataProtector();

    public string Issue(User user) => For(user).Protect("reset", TimeSpan.FromMinutes(Minutes));

    public bool Verify(User user, string token)
    {
        try { return For(user).Unprotect(token) == "reset"; }
        catch (CryptographicException) { return false; }
        catch (FormatException) { return false; }
    }
}
