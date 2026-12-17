using System.Security.Cryptography;
using System.Text;
using prjBackend.Data;
using prjBackend.Data.Entities;
using prjBackend.Dtos.UserDto;
using BCryptHash = BCrypt.Net.BCrypt;

namespace prjBackend.Services;

internal static class MemberPasswords
{
    public const string Error = "密碼不可空白、含 NUL 字元或超過 72 個 UTF-8 位元組。";

    public static bool IsValid(string password) =>
        !string.IsNullOrWhiteSpace(password) && !password.Contains('\0')
        && Encoding.UTF8.GetByteCount(password) <= 72;

    public static string Hash(string password)
    {
        if (!IsValid(password)) throw new ArgumentException(Error);
        return BCryptHash.HashPassword(password, workFactor: 12);
    }

    public static User? Authenticate(AppDbContext db, LoginDto login)
    {
        if (!IsValid(login.Password)) return null;
        var user = db.Users.FirstOrDefault(x => x.Email == login.Email);
        if (user == null || string.IsNullOrEmpty(user.Password)) return null;

        if (user.Password.StartsWith("$2", StringComparison.Ordinal))
        {
            try
            {
                return BCryptHash.Verify(login.Password, user.Password) ? user : null;
            }
            catch (BCrypt.Net.SaltParseException) { return null; }
        }

        // 舊會員首次成功登入時升級，避免並行重設密碼被覆寫。
        if (!CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(login.Password), Encoding.UTF8.GetBytes(user.Password)))
            return null;

        user.Password = Hash(login.Password);
        try { db.SaveChanges(); }
        catch (Microsoft.EntityFrameworkCore.DbUpdateConcurrencyException) { return null; }
        return user;
    }
}
