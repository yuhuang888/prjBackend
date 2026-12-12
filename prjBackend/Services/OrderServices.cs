using Microsoft.EntityFrameworkCore;
using prjBackend.Data;
using prjBackend.Data.Entities;

namespace prjBackend.Services
{
    public class OrderServices
    {
        private readonly AppDbContext _context;
        private readonly UserJwtServices _userJwtServices;
        public OrderServices(AppDbContext context, UserJwtServices userJwtServices)
        {
            _context = context;
            _userJwtServices = userJwtServices;
        }

        // 從 JWT 的 Uid Claim 取得目前登入會員 ID 全部的訂單資料
        public async Task<List<Order?>> GetOrderAsync()
        {
            var uid = _userJwtServices.JGetId();
            if (uid == null)
                return null;

            var orders = await _context.Orders.Where(o => o.UserId == uid.Value)
                .ToListAsync();
            
            return orders;
        }

        // 從 JWT 的 Uid Claim 取得目前登入會員 ID 單筆的訂單資料
        public async Task<Order?> GetOrderAsync(int orderId)
        {
            var uid = _userJwtServices.JGetId();
            if (uid == null)
                return null;

            var order = await _context.Orders.FirstOrDefaultAsync(o => o.Id == orderId && o.UserId == uid.Value);

            return order;
        }
    }
}
