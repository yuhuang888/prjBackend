
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using prjBackend.Data;
using prjBackend.DTOs;
using prjBackend.Services;
using System.Security.Claims;

namespace prjBackend.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class OrdersController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly OrderServices _orderServices;

        public OrdersController(AppDbContext context, OrderServices orderServices)
        {
            _context = context;
            _orderServices = orderServices;
        }

        // GET: api/orders/my
        // 會員查看自己的所有訂單
        [Authorize]
        [HttpGet("my-orders")]
        public async Task<IActionResult> GetMyOrders()
        {
            var orders = await _orderServices.GetOrderAsync();

            return Ok(orders);
        }

        // GET: api/orders/my/1
        // 會員查看自己的單筆訂單
        [Authorize]
        [HttpGet("{orderId:int}")]
        public async Task<IActionResult> GetOrder(int orderId)
        {
            var order = await _orderServices.GetOrderAsync(orderId);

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
