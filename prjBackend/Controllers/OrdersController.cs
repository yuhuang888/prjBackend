
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using prjBackend.Data;
using prjBackend.DTOs;
using prjBackend.Services;

namespace prjBackend.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class OrdersController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly OrderServices _orderServices;

        private readonly UserJwtServices _userJwtServices;

        public OrdersController(AppDbContext context, OrderServices orderServices, UserJwtServices userJwtServices)
        {
            _context = context;
            _orderServices = orderServices;
            _userJwtServices = userJwtServices;
        }

        // GET: api/orders/my-orders
        // 會員查看自己的所有訂單
        [Authorize]
        [HttpGet("my-orders")]
        public async Task<IActionResult> GetMyOrders()
        {
            if (_userJwtServices.JGetId() is not int uid) return Unauthorized();
            var orders = await _orderServices.GetMyOrdersAsync(uid);

            return Ok(orders);
        }

        // GET: api/orders/1
        // 會員查看自己的單筆訂單
        [Authorize]
        [HttpGet("{orderId:int}")]
        public async Task<IActionResult> GetOrder(int orderId)
        {
            if (_userJwtServices.JGetId() is not int uid) return Unauthorized();
            var order = await _orderServices.GetOrderAsync(uid, orderId);
            if (order == null) return NotFound(new { message = "找不到此訂單。" });

            return Ok(order);
        }

        // 綠界支付
        public record CreateDeposit(int CarId, decimal ExpectedAmount, bool RequireSandbox = false);

        [Authorize]
        [HttpPost]
        public async Task<IActionResult> Create(CreateDeposit dto, [FromServices] DepositService service)
        {
            if (_userJwtServices.JGetId() is not int uid) return Unauthorized();
            return Ok(await service.CreateAsync(uid, dto.CarId, dto.ExpectedAmount, dto.RequireSandbox));
        }

        [Authorize]
        [HttpPost("{id:int}/checkout")]
        [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("member-auth")]
        public async Task<IActionResult> Checkout(int id, [FromServices] DepositService service, CancellationToken ct)
        {
            if (_userJwtServices.JGetId() is not int uid) return Unauthorized();
            var result = await service.ResumeAsync(id, uid, ct);
            return result == null ? NotFound(new { message = "找不到此訂單。" }) : Ok(result);
        }

        [Authorize]
        [HttpPost("{id:int}/refresh")]
        [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("member-auth")]
        public async Task<IActionResult> Refresh(int id, [FromServices] DepositService service, CancellationToken ct)
        {
            if (_userJwtServices.JGetId() is not int uid) return Unauthorized();
            var confirmed = await service.RefreshAsync(id, uid, ct);
            return Ok(new { confirmed });
        }

        [AllowAnonymous]
        [HttpPost("ecpay/notify")]
        [Consumes("application/x-www-form-urlencoded")]
        [RequestSizeLimit(32768)]
        public async Task<IActionResult> Notify([FromServices] DepositService service, CancellationToken ct)
        {
            var id = await service.ReceiveAsync(await Request.ReadFormAsync(ct), false, ct);
            return Content(id.HasValue ? "1|OK" : "0|Unconfirmed", "text/plain");
        }

        [AllowAnonymous]
        [HttpPost("ecpay/return")]
        [Consumes("application/x-www-form-urlencoded")]
        [RequestSizeLimit(32768)]
        public async Task<IActionResult> PaymentReturn([FromServices] DepositService service,
            [FromServices] EcpayGateway gateway, CancellationToken ct)
        {
            var id = await service.ReceiveAsync(await Request.ReadFormAsync(ct), true, ct);
            if (id == null) return BadRequest("無法驗證付款結果，請從會員中心查詢訂單。");
            Response.Headers.Location = gateway.ResultUrl(id.Value);
            return StatusCode(StatusCodes.Status303SeeOther);
        }

        // PUT: api/orders/1/payment-status
        // 管理員手動更新訂金付款狀態
        [Authorize(Roles = "admin,Admin")]

        [HttpPut("{id:int}/payment-status")]
        public async Task<IActionResult> UpdatePaymentStatus(
            int id,
            [FromBody] UpdateOrderPaymentStatusDto dto)
        {
            var validStatuses = new[] { "未付款", "已付款" };

            if (!validStatuses.Contains(dto.PaymentStatus))
            {
                return BadRequest("付款狀態只能是「未付款」或「已付款」。");
            }

            var order = await _context.Orders
                .FirstOrDefaultAsync(o => o.Id == id);

            if (order == null)
            {
                return NotFound("找不到此訂單。");
            }

            if (order.PaymentMethod == DepositService.Method)
                return Conflict("綠界訂單請透過金流查詢確認付款。");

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
