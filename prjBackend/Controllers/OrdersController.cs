
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using prjBackend.Data;
using prjBackend.DTOs;
using System.Security.Claims;

namespace prjBackend.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class OrdersController : ControllerBase
    {
        private readonly AppDbContext _context;

        public OrdersController(AppDbContext context)
        {
            _context = context;
        }

        //從 JWT 的 Uid Claim 取得目前登入會員 ID
        private int? GetCurrentUserId()
        {
            var userIdClaim =
                User.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? User.FindFirstValue("Uid")
                ?? User.FindFirstValue("sub");

            if (int.TryParse(userIdClaim, out int userId))
            {
                return userId;
            }

            return null;
        }


        //測試用
        //private int? GetCurrentUserId()
        //{
        //    return 1;
        //}

        // GET: api/orders/my
        // 會員查看自己的所有訂單
        [Authorize]
        //[AllowAnonymous]   //測試用
        [HttpGet("my")]
        public async Task<IActionResult> GetMyOrders()
        {
            var uid = GetCurrentUserId();

            if (uid == null)
            {
                return Unauthorized(new
                {
                    message = "無法取得登入會員的 ID，請確認 JWT 是否包含 Uid Claim。"
                });
            }

            var orders = await (
                from order in _context.Orders.AsNoTracking()
                join car in _context.Cars.AsNoTracking()
                    on order.CarId equals car.Id
                where order.UserId == uid.Value
                orderby order.CreatedAt descending
                select new OrderDto
                {
                    Id = order.Id,
                    OrderNo = order.OrderNo,
                    CarId = order.CarId,
                    Brand = car.Brand,
                    Model = car.Model,
                    ProductionYear = car.ProductionYear,
                    DepositAmount = order.DepositAmount,
                    PaymentStatus = order.PaymentStatus,
                    PaymentMethod = order.PaymentMethod,
                    CreatedAt = order.CreatedAt,
                    PaidAt = order.PaidAt
                }
            ).ToListAsync();

            return Ok(new
            {
                totalCount = orders.Count,
                data = orders
            });
        }

        // GET: api/orders/my/1
        // 會員查看自己的單筆訂單
        [Authorize]
        //[AllowAnonymous]   //測試用
        [HttpGet("my/{id:int}")]
        public async Task<IActionResult> GetMyOrder(int id)
        {
            var uid = GetCurrentUserId();

            if (uid == null)
            {
                return Unauthorized(new
                {
                    message = "無法取得登入會員的 ID，請確認 JWT 是否包含 Uid Claim。"
                });
            }

            var order = await (
                from o in _context.Orders.AsNoTracking()
                join car in _context.Cars.AsNoTracking()
                    on o.CarId equals car.Id
                where o.Id == id && o.UserId == uid.Value
                select new OrderDto
                {
                    Id = o.Id,
                    OrderNo = o.OrderNo,
                    CarId = o.CarId,
                    Brand = car.Brand,
                    Model = car.Model,
                    ProductionYear = car.ProductionYear,
                    DepositAmount = o.DepositAmount,
                    PaymentStatus = o.PaymentStatus,
                    PaymentMethod = o.PaymentMethod,
                    CreatedAt = o.CreatedAt,
                    PaidAt = o.PaidAt
                }
            ).FirstOrDefaultAsync();

            if (order == null)
            {
                return NotFound(new
                {
                    message = "找不到此訂單。"
                });
            }

            return Ok(order);
        }

        // PUT: api/orders/1/payment-status
        // 管理員手動更新訂金付款狀態
        [Authorize(Roles = "admin,Admin")]
        //[AllowAnonymous]   //測試用
        [HttpPut("{id:int}/payment-status")]
        public async Task<IActionResult> UpdatePaymentStatus(
            int id,
            [FromBody] UpdateOrderPaymentStatusDto dto)
        {
            var validStatuses = new[] { "未付款", "已付款" };

            if (!validStatuses.Contains(dto.PaymentStatus))
            {
                return BadRequest(new
                {
                    message = "付款狀態只能是「未付款」或「已付款」。"
                });
            }

            var order = await _context.Orders
                .FirstOrDefaultAsync(o => o.Id == id);

            if (order == null)
            {
                return NotFound(new
                {
                    message = "找不到此訂單。"
                });
            }

            order.PaymentStatus = dto.PaymentStatus;

            order.PaidAt = dto.PaymentStatus == "已付款"
                ? DateTime.Now
                : null;

            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "付款狀態更新成功。",
                id = order.Id,
                orderNo = order.OrderNo,
                paymentStatus = order.PaymentStatus,
                paidAt = order.PaidAt
            });
        }
    }
}
