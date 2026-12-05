using prjBackend.Data;
using prjBackend.Data.Entities;
using prjBackend.Dtos.UserDto;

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
                RoleId = 2
            };
            return (user);
        }
    }
}
