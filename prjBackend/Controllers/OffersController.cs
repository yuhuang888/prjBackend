
using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using prjBackend.Data;
using prjBackend.Data.Entities;
using prjBackend.DTOs;

namespace prjBackend.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]

    // 測試期間暫時停用 JWT 驗證
    //[AllowAnonymous]
    public class OffersController : ControllerBase
    {
        private readonly AppDbContext _context;

        public OffersController(AppDbContext context)
        {
            _context = context;
        }

        // 從 JWT 取得目前登入會員的 UserId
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

        // 測試用：固定使用 UserId = 1
        //private int? GetCurrentUserId()
        //{
        //    return 1;
        //}

        // POST: api/offers
        // 會員提出議價
        [HttpPost]
        public async Task<IActionResult> CreateOffer(
            [FromBody] CreateOfferDto dto)
        {
            var userId = GetCurrentUserId();

            if (userId == null)
            {
                return Unauthorized(new
                {
                    message = "無法取得登入會員資料，請重新登入。"
                });
            }

            if (dto.OfferPrice <= 0)
            {
                return BadRequest(new
                {
                    message = "議價金額必須大於 0。"
                });
            }

            // 確認車輛存在且仍在上架中
            var car = await _context.Cars
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.Id == dto.CarId);

            if (car == null)
            {
                return NotFound(new
                {
                    message = "找不到這台車。"
                });
            }

            if (car.Status != "上架中")
            {
                return BadRequest(new
                {
                    message = "此車輛目前未上架，無法議價。"
                });
            }


            // 同一位會員對同一台車，只能有一筆待處理議價
            var hasActiveOffer = await _context.Offers
                .AnyAsync(o =>
                    o.CarId == dto.CarId &&
                    o.UserId == userId.Value &&
                    o.Status == "Pending");

            if (hasActiveOffer)
            {
                return Conflict(new
                {
                    message = "你對這台車已有一筆待處理的議價，請等待管理員回覆或先取消議價。"
                });
            }


            var offer = new Offer
            {
                CarId = dto.CarId,
                UserId = userId.Value,
                OfferPrice = dto.OfferPrice,
                Status = "Pending",
                CreatedAt = DateTime.Now,
                UpdatedAt = null
            };

            _context.Offers.Add(offer);
            await _context.SaveChangesAsync();

            var result = new OfferDto
            {
                Id = offer.Id,
                CarId = offer.CarId,
                UserId = offer.UserId,
                OfferPrice = offer.OfferPrice,
                Status = offer.Status,
                CreatedAt = offer.CreatedAt,
                UpdatedAt = offer.UpdatedAt
            };

            return CreatedAtAction(
                nameof(GetMyOffers),
                null,
                new
                {
                    message = "議價已送出，請等待管理員處理。",
                    data = result
                });
        }

        // GET: api/offers/my
        // 只查詢目前登入會員自己的議價紀錄
        [HttpGet("my")]
        public async Task<IActionResult> GetMyOffers()
        {
            var userId = GetCurrentUserId();

            if (userId == null)
            {
                return Unauthorized(new
                {
                    message = "無法取得登入會員資料，請重新登入。"
                });
            }

            var offers = await _context.Offers
                .AsNoTracking()
                .Where(o => o.UserId == userId.Value)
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

        // POST: api/offers/1/cancel
        // 會員取消自己的待處理議價
        [HttpPost("{id:int}/cancel")]
        public async Task<IActionResult> CancelOffer(int id)
        {
            var userId = GetCurrentUserId();

            if (userId == null)
            {
                return Unauthorized(new
                {
                    message = "無法取得登入會員資料，請重新登入。"
                });
            }

            // 只能找到目前登入會員自己的議價
            var offer = await _context.Offers
                .FirstOrDefaultAsync(o =>
                    o.Id == id &&
                    o.UserId == userId.Value);

            if (offer == null)
            {
                return NotFound(new
                {
                    message = "找不到這筆議價紀錄，或你沒有權限操作。"
                });
            }

            // 只有待處理的議價可以取消
            if (offer.Status != "Pending")
            {
                return Conflict(new
                {
                    message = "只有待處理的議價可以取消。"
                });
            }

            offer.Status = "Cancelled";
            offer.UpdatedAt = DateTime.Now;

            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "已成功取消議價。",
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
