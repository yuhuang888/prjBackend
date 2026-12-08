using prjBackend.Data;
using prjBackend.Data.Entities;
using prjBackend.Dtos.UserDto;

namespace prjBackend.Services
{
    public class UserFvServices
    {
        private readonly AppDbContext _db;
        private readonly IConfiguration _config;
        public UserFvServices(AppDbContext db, IConfiguration config)
        {
            _db = db;
            _config = config;
        }
        public UserFavorite create(UserFvDto param)
        {
            var fav = new UserFavorite
            {
                UserId = param.UserId,
                CarId = param.CarId
            };
            return (fav);
        }
    }
}
