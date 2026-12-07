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
        public User Create(UserDto param)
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

            return (user);
        }
        public User Edit(int id, UserDto param)
        {
            var user = _db.Users.FirstOrDefault(x => x.Id == id);

            user.Email = param.Email;
            user.Name = param.Name;
            user.Phone = param.Phone;
            user.IdentityNumber = param.IdentityNumber;
            user.Address = param.Address;

            _db.SaveChanges();

            return (user);
        }
    }
}
