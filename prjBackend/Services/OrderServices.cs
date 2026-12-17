using Microsoft.EntityFrameworkCore;
using prjBackend.Data;
using prjBackend.DTOs;

namespace prjBackend.Services
{
    public class OrderServices
    {
        private readonly AppDbContext _context;

        public OrderServices(AppDbContext context)
        {
            _context = context;
        }

        private IQueryable<OrderDto> MemberOrders(int userId)
        {
            return _context.Orders.AsNoTracking()
                .Where(o => o.UserId == userId)
                .Select(o => new OrderDto
                {
                    Id = o.Id,
                    OrderNo = o.OrderNo,
                    CarId = o.CarId,
                    Brand = o.Car.Brand,
                    Model = o.Car.Model,
                    ProductionYear = o.Car.ProductionYear,
                    ImageUrl = o.Car.CarImages.OrderByDescending(i => i.IsPrimary)
                        .ThenBy(i => i.Id).Select(i => i.ImageUrl).FirstOrDefault(),
                    DepositAmount = o.DepositAmount,
                    PaymentStatus = o.PaymentStatus,
                    PaymentMethod = o.PaymentMethod,
                    CreatedAt = o.CreatedAt,
                    PaidAt = o.PaidAt
                });
        }

        public Task<List<OrderDto>> GetMyOrdersAsync(int userId) =>
            MemberOrders(userId).OrderByDescending(o => o.CreatedAt)
                .ThenByDescending(o => o.Id).ToListAsync();

        public Task<OrderDto?> GetOrderAsync(int userId, int orderId) =>
            MemberOrders(userId).FirstOrDefaultAsync(o => o.Id == orderId);
    }
}
