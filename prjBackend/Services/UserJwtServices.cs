using Microsoft.EntityFrameworkCore;
using prjBackend.Data;
using prjBackend.Data.Entities;
using prjBackend.Dtos.UserDto;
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
        private int? GetCurrentUserId()
        {
            var userId = _httpContextAccessor.HttpContext?
                .User.FindFirst("sub")?.Value;

            if (!int.TryParse(userId, out var id))
                return null;

            return id;
        }

        // 登入
        public object? Login(LoginDto param)
        {
            var user = _db.Users.FirstOrDefault(x => x.Email == param.Email && x.Password == param.Password);
            if (user == null) return null;
            return new
            {
                name = user.Name,
                account = user.Email,
                accessToken = _jwt.Create(user.Id),
                tokenType = "Bearer"
            };
        }

        // 註冊
        public async Task<User> Create(UserDto param)
        {
            var user = new User
            {
                Email = param.Email,
                Password = param.Password,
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

        // 編輯使用者資訊
        public async Task<User?> Edit(UserDto param)
        {
            var userId = GetCurrentUserId();
            if (userId == null)
                return null;

            var user = _db.Users.FirstOrDefault(x => x.Id == userId.Value);

            if (user == null)
                return null;

            user.Email = param.Email;
            user.Name = param.Name;
            user.Phone = param.Phone;
            user.IdentityNumber = param.IdentityNumber;
            user.Address = param.Address;

            await _db.SaveChangesAsync();

            return (user);
        }

        // 取得使用者資訊
        public async Task<User?> GetUser(int id)
        {
            var userId = GetCurrentUserId();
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
                Address = x.Address
            })
            .FirstOrDefaultAsync();
        }
    }
}
