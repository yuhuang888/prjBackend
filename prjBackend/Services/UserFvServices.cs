using Microsoft.EntityFrameworkCore;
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
        public async Task<bool> CreateAsync(int userId, UserFvDto param)
        {
            var carExists = await _db.Cars.AnyAsync(c => c.Id == param.CarId);
            if (!carExists)
                return false;

            var alreadySaved = await _db.UserFavorites
                .AnyAsync(f => f.UserId == userId && f.CarId == param.CarId);

            if (alreadySaved)
                return true;

            var favorite = new UserFavorite
            {
                UserId = userId,
                CarId = param.CarId
            };

            _db.UserFavorites.Add(favorite);

            try
            {
                await _db.SaveChangesAsync();
            }
            catch (DbUpdateException ex)
                when (ex.InnerException is Microsoft.Data.SqlClient.SqlException
                { Number: 2601 or 2627 })
            {
                // 兩個請求同時收藏同一台車時，另一個請求已經寫入成功。
                _db.Entry(favorite).State = EntityState.Detached;
            }

            return true;
        }

        // 查詢使用者的喜愛清單
        public async Task<object> GetFavoritesAsync(int userId)
        {
            return await _db.UserFavorites
                .AsNoTracking()
                .Where(f => f.UserId == userId)
                .OrderByDescending(f => f.CreatedAt)
                .ThenBy(f => f.CarId)
                .Select(f => new
                {
                    createdAt = f.CreatedAt,
                    car = new
                    {
                        id = f.CarId,
                        brand = f.Car.Brand,
                        model = f.Car.Model,
                        productionYear = f.Car.ProductionYear,
                        mileage = f.Car.Mileage,
                        sellingPrice = f.Car.SellingPrice,
                        status = f.Car.Status,
                        branchId = f.Car.BranchId,
                        imageUrl = f.Car.CarImages
                            .OrderByDescending(i => i.IsPrimary)
                            .ThenBy(i => i.Id)
                            .Select(i => i.ImageUrl)
                            .FirstOrDefault()
                    }
                })
                .ToListAsync();
        }

        // 移除使用者的喜愛清單
        public async Task RemoveAsync(int userId, int carId)
        {
            await _db.UserFavorites
                .Where(f => f.UserId == userId && f.CarId == carId)
                .ExecuteDeleteAsync();
        }
    }
}
