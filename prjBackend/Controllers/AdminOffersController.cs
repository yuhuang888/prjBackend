using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using prjBackend.Data;
using prjBackend.DTOs;

namespace prjBackend.Controllers
{
    [Route("api/admin/offers")]
    [ApiController]
    [Authorize(Roles = "admin")]

    // 測試期間暫時停用 JWT 與 admin 角色驗證
    //[AllowAnonymous]
    public class AdminOffersController : ControllerBase
    {
        private readonly AppDbContext _context;

        public AdminOffersController(AppDbContext context)
        {
            _context = context;
        }

        // GET: api/admin/offers
        // 查詢全部議價，可依狀態篩選
        [HttpGet]
        public async Task<IActionResult> GetOffers(
            [FromQuery] string? status = null)
        {
            var query = _context.Offers
                .AsNoTracking()
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(status))
            {
                var validStatuses = new[]
                {
                    "Pending", "Accepted", "Rejected","Cancelled"
                };

                if (!validStatuses.Contains(status))
                {
                    return BadRequest(new
                    {
                        message = "狀態只能是 Pending、Accepted 或 Rejected。"
                    });
                }

                query = query.Where(o => o.Status == status);
            }

            var offers = await query
                .OrderByDescending(o => o.CreatedAt)
                .Select(o => new OfferDto
                {
                    Id = o.Id,
                    CarId = o.CarId,
                    UserId = o.UserId,
                    OfferPrice = o.OfferPrice,
                    Status = o.Status,
                    CreatedAt = o.CreatedAt,
                    UpdatedAt = o.UpdatedAt
                })
                .ToListAsync();

            return Ok(new
            {
                message = "查詢議價紀錄成功。",
                data = offers
            });
        }

        // GET: api/admin/offers/1
        // 查詢單筆議價
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetOffer(int id)
        {
            var offer = await _context.Offers
                .AsNoTracking()
                .Where(o => o.Id == id)
                .Select(o => new OfferDto
                {
                    Id = o.Id,
                    CarId = o.CarId,
                    UserId = o.UserId,
                    OfferPrice = o.OfferPrice,
                    Status = o.Status,
                    CreatedAt = o.CreatedAt,
                    UpdatedAt = o.UpdatedAt
                })
                .FirstOrDefaultAsync();

            if (offer == null)
            {
                return NotFound(new
                {
                    message = "找不到這筆議價紀錄。"
                });
            }

            return Ok(new
            {
                message = "查詢議價紀錄成功。",
                data = offer
            });
        }

        // POST: api/admin/offers/1/accept
        // 接受議價
        [HttpPost("{id:int}/accept")]
        public async Task<IActionResult> AcceptOffer(int id)
        {
            var offer = await _context.Offers
                .FirstOrDefaultAsync(o => o.Id == id);

            if (offer == null)
            {
                return NotFound(new
                {
                    message = "找不到這筆議價紀錄。"
                });
            }

            if (offer.Status != "Pending")
            {
                return Conflict(new
                {
                    message = "這筆議價已經處理過，無法再次處理。"
                });
            }

            offer.Status = "Accepted";
            offer.UpdatedAt = DateTime.Now;

            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "已接受這筆議價。",
                data = new OfferDto
                {
                    Id = offer.Id,
                    CarId = offer.CarId,
                    UserId = offer.UserId,
                    OfferPrice = offer.OfferPrice,
                    Status = offer.Status,
                    CreatedAt = offer.CreatedAt,
                    UpdatedAt = offer.UpdatedAt
                }
            });
        }

        // POST: api/admin/offers/1/reject
        // 拒絕議價
        [HttpPost("{id:int}/reject")]
        public async Task<IActionResult> RejectOffer(int id)
        {
            var offer = await _context.Offers
                .FirstOrDefaultAsync(o => o.Id == id);

            if (offer == null)
            {
                return NotFound(new
                {
                    message = "找不到這筆議價紀錄。"
                });
            }

            if (offer.Status != "Pending")
            {
                return Conflict(new
                {
                    message = "這筆議價已經處理過，無法再次處理。"
                });
            }

            offer.Status = "Rejected";
            offer.UpdatedAt = DateTime.Now;

            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "已拒絕這筆議價。",
                data = new OfferDto
                {
                    Id = offer.Id,
                    CarId = offer.CarId,
                    UserId = offer.UserId,
                    OfferPrice = offer.OfferPrice,
                    Status = offer.Status,
                    CreatedAt = offer.CreatedAt,
                    UpdatedAt = offer.UpdatedAt
                }
            });
        }
    }
}
