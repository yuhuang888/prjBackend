
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using prjBackend.Data;
using prjBackend.Data.Entities;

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

        // GET: api/orders
        [HttpGet]
        public async Task<IActionResult> GetOrders()
        {
            var orders = await _context.Orders
                .AsNoTracking()
                .ToListAsync();

            return Ok(orders);
        }

        // POST: api/orders
        [HttpPost]
        public async Task<IActionResult> CreateOrder(
            [FromBody] Order order)
        {
            _context.Orders.Add(order);

            await _context.SaveChangesAsync();

            return CreatedAtAction(
                nameof(GetOrders),
                new { id = order.Id },
                order);
        }

        // PUT: api/orders/1
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateOrder(
            int id,
            [FromBody] Order updatedOrder)
        {
            var order = await _context.Orders.FindAsync(id);

            if (order == null)
            {
                return NotFound(new { message = "找不到這筆訂單" });
            }

            order.OrderNo = updatedOrder.OrderNo;
            order.CarId = updatedOrder.CarId;
            order.UserId = updatedOrder.UserId;
            order.DepositAmount = updatedOrder.DepositAmount;
            order.PaymentStatus = updatedOrder.PaymentStatus;
            order.PaymentMethod = updatedOrder.PaymentMethod;
            order.TradeNo = updatedOrder.TradeNo;
            order.PaidAt = updatedOrder.PaidAt;

            await _context.SaveChangesAsync();

            return Ok(order);
        }

        // DELETE: api/orders/1
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteOrder(int id)
        {
            var order = await _context.Orders.FindAsync(id);

            if (order == null)
            {
                return NotFound(new { message = "找不到這筆訂單" });
            }

            _context.Orders.Remove(order);

            await _context.SaveChangesAsync();

            return Ok(new { message = "訂單刪除成功" });
        }



    }
}
