using Microsoft.EntityFrameworkCore;
using prjBackend.Data;
using prjBackend.Data.Entities;
using prjBackend.Dtos.UserDto;
using System.Net;

namespace prjBackend.Services
{
    public class UserServices
    {
        private readonly IConfiguration _config;
        private readonly AppDbContext _db;

        public UserServices(IConfiguration config, AppDbContext db)
        {
            _config = config;
            _db = db;
        }
        public object? Login(LoginDto param)
        {
            var user = _db.Users.FirstOrDefault(x => x.Email == param.Email && x.Password == param.Password);
            if (user == null) return null;
            return new
            {
                name = user.Name,
                account = user.Email,
            };
        }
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
        public async Task<User> Edit(int id, UserDto param)
        {
            var user = _db.Users.FirstOrDefault(x => x.Id == id);

            user.Email = param.Email;
            user.Name = param.Name;
            user.Phone = param.Phone;
            user.IdentityNumber = param.IdentityNumber;
            user.Address = param.Address;

            await _db.SaveChangesAsync();

            return (user);
        }
        public async Task<User?> GetById(int id)
        {
            return await _db.Users.AsNoTracking().Where(x => x.Id == id)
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
