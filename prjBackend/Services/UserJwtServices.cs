using Microsoft.EntityFrameworkCore;
using prjBackend.Data;
using prjBackend.Data.Entities;
using prjBackend.Dtos.UserDto;
using Google.Apis.Auth;
using System.Net;

namespace prjBackend.Services
{
    public class UserJwtServices
    {
        private readonly IConfiguration _config;
        private readonly AppDbContext _db;
        private readonly JwtServices _jwt;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public UserJwtServices(IConfiguration config, AppDbContext db, JwtServices jwt, IHttpContextAccessor httpContextAccessor)
        {
            _config = config;
            _db = db;
            _jwt = jwt;
            _httpContextAccessor = httpContextAccessor;
        }

        // 從jwt拿id
        public int? JGetId()
        {
            var userId = _httpContextAccessor.HttpContext?
                .User.FindFirst("Uid")?.Value;

            if (!int.TryParse(userId, out var id))
                return null;

            return id;
        }

        //google登入驗證
        public async Task<GoogleJsonWebSignature.Payload?> VerifyGoogleCredentialAsync(string credential)
        {
            var clientId = _config["Google:ClientId"];

            if (string.IsNullOrWhiteSpace(clientId))
                throw new InvalidOperationException("後端缺少 Google:ClientId 設定。");

            var settings = new GoogleJsonWebSignature.ValidationSettings
            {
                Audience = new[] { clientId }
            };

            try
            {
                return await GoogleJsonWebSignature.ValidateAsync(credential, settings);
            }
            catch (InvalidJwtException)
            {
                return null;
            }
        }
        public async Task<User?> FindGoogleUserAsync(string googleSubject)
        {
            return await _db.Users.FirstOrDefaultAsync(user =>
                user.AuthProvider == "Google" &&
                user.ProviderId == googleSubject);
        }
        public async Task<(User? Member, bool Created)> GetOrCreateGoogleUserAsync(GoogleJsonWebSignature.Payload payload)
        {
            await using var transaction = await _db.Database.BeginTransactionAsync(
                System.Data.IsolationLevel.Serializable);

            var existing = await FindGoogleUserAsync(payload.Subject);
            if (existing != null)
            {
                await transaction.CommitAsync();
                return (existing, false);
            }

            var newUser = BuildGoogleUser(payload);

            if (await _db.Users.AnyAsync(user => user.Email == newUser.Email))
            {
                await transaction.CommitAsync();
                return (null, false);
            }

            _db.Users.Add(newUser);
            await _db.SaveChangesAsync();
            await transaction.CommitAsync();

            return (newUser, true);
        }
        private static User BuildGoogleUser(GoogleJsonWebSignature.Payload payload)
        {
            var email = payload.Email?.Trim();

            if (!payload.EmailVerified || string.IsNullOrWhiteSpace(email))
                throw new InvalidOperationException("Google 帳號缺少已驗證的 Email。");

            var name = payload.Name?.Trim();
            if (string.IsNullOrWhiteSpace(name))
                name = email.Split('@')[0];

            return new User
            {
                Email = email,
                Name = name.Length > 50 ? name[..50] : name,
                AuthProvider = "Google",
                ProviderId = payload.Subject,
                RoleId = 2,
                Password = MemberPasswords.Hash(Convert.ToHexString(
                    System.Security.Cryptography.RandomNumberGenerator.GetBytes(32)))
            };
        }

        public static bool NeedsProfile(User user) =>
            string.IsNullOrWhiteSpace(user.Name) || string.IsNullOrWhiteSpace(user.Phone) ||
            string.IsNullOrWhiteSpace(user.IdentityNumber) || string.IsNullOrWhiteSpace(user.Address);

        public object CreateLoginResult(User user, string loginMethod)
        {
            return new
            {
                name = user.Name,
                account = user.Email,
                needsProfile = loginMethod == "Google" && NeedsProfile(user),
                accessToken = _jwt.Create(user.Id, loginMethod),
                tokenType = "Bearer"
            };
        }

        // 登入
        public object? Login(LoginDto param)
        {
            var user = MemberPasswords.Authenticate(_db, param);
            if (user == null) return null;
            
            return CreateLoginResult(user, "Password");
        }

        // 註冊
        public async Task<User> Create(UserDto param)
        {
            var user = new User
            {
                Email = param.Email,
                Password = MemberPasswords.Hash(param.Password),
                Name = param.Name,
                Phone = param.Phone,
                IdentityNumber = param.IdentityNumber,
                Address = param.Address,
                RoleId = 2
            };
            _db.Users.Add(user);

            await _db.SaveChangesAsync();

            return (user);
        }

        // 取得使用者資訊
        public async Task<User?> GetUser()
        {
            var userId = JGetId();
            if (userId == null)
                return null;

            return await _db.Users.AsNoTracking().Where(x => x.Id == userId.Value)  
                .Select(x => new User
            {
                Id = x.Id,
                Email = x.Email,
                Name = x.Name,
                Phone = x.Phone,
                IdentityNumber = x.IdentityNumber,
                CreatedAt = x.CreatedAt,
                Address = x.Address
            })
            .FirstOrDefaultAsync();
        }

        // 僅補齊目前 Google 會員的資料，避免兩個分頁重複寫入身分證字號。
        public async Task<bool> CompleteGoogleProfile(CompleteProfileDto input, CancellationToken ct)
        {
            var id = JGetId();
            if (id == null) return false;
            var user = await GetUser();
            if (user == null || !NeedsProfile(user)) return false;

            var identity = string.IsNullOrWhiteSpace(user.IdentityNumber)
                ? input.IdentityNumber?.Trim().ToUpperInvariant() : user.IdentityNumber;
            if (string.IsNullOrWhiteSpace(identity)) return false;

            var affected = await _db.Users
                .Where(x => x.Id == id.Value && x.AuthProvider == "Google"
                    && x.IdentityNumber == user.IdentityNumber && x.Phone == user.Phone
                    && x.Name == user.Name && x.Address == user.Address)
                .ExecuteUpdateAsync(set => set
                    .SetProperty(x => x.Name, input.Name.Trim())
                    .SetProperty(x => x.Phone, input.Phone.Trim())
                    .SetProperty(x => x.IdentityNumber, identity)
                    .SetProperty(x => x.Address, input.Address.Trim()), ct);
            return affected == 1;
        }

        // 修改使用者資訊
        public async Task<User?> Edit(UserDto param)
        {
            var userId = JGetId();
            if (userId == null)
                return null;

            var user = _db.Users.FirstOrDefault(x => x.Id == userId.Value);

            if (user == null)
                return null;

            user.Name = param.Name;
            user.Phone = param.Phone;
            user.Address = param.Address;

            await _db.SaveChangesAsync();

            return (user);
        }
    }
}
