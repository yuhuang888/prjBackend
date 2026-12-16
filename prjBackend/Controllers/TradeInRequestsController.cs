
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using prjBackend.Data;
using prjBackend.Data.Entities;
using prjBackend.DTOs;

namespace prjBackend.Controllers
{
    [Route("api/tradeinrequests")]
    [ApiController]
    [Authorize]
    public class TradeInRequestsController : ControllerBase
    {
        private readonly AppDbContext _context;

        public TradeInRequestsController(AppDbContext context)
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

        //private int? GetCurrentUserId()
        //{
        //    // 僅供本機開發測試使用
        //    return 1;
        //}

        // POST: api/tradeinrequests
        // 會員提交賣車申請
        [HttpPost]
        public async Task<ActionResult<TradeInRequestResponseDto>>
            Create([FromBody] CreateTradeInRequestDto dto)
        {
            var userId = GetCurrentUserId();

            if (userId == null)
            {
                return Unauthorized(new
                {
                    message = "無法取得目前登入會員的身分，請重新登入。"
                });
            }

            // 圖片數量限制：最多 10 張
            var imageUrls = dto.ImageUrls ?? new List<string>();

            if (imageUrls.Count > 10)
            {
                return BadRequest(new
                {
                    message = "車輛照片最多只能提供 10 張。"
                });
            }

            // 驗證圖片路徑
            foreach (var url in imageUrls)
            {
                if (string.IsNullOrWhiteSpace(url))
                {
                    return BadRequest(new
                    {
                        message = "圖片路徑不可為空。"
                    });
                }

                if (url.Trim().Length > 255)
                {
                    return BadRequest(new
                    {
                        message = "圖片路徑不可超過 255 個字元。"
                    });
                }
            }

            var request = new TradeInRequest
            {
                UserId = userId.Value,
                Brand = dto.Brand.Trim(),
                Model = dto.Model.Trim(),
                ProductionYear = dto.ProductionYear,
                Mileage = dto.Mileage,
                ExpectedPrice = dto.ExpectedPrice,
                Status = "待審核",
                CreatedAt = DateTime.Now
            };

            // 將圖片資料加入申請的 Images 導覽集合
            foreach (var url in imageUrls)
            {
                request.TradeImages.Add(new TradeImage
                {
                    ImageUrl = url.Trim(),
                    CreatedAt = DateTime.Now
                });
            }

            _context.TradeInRequests.Add(request);

            // 同時儲存申請資料及關聯圖片
            await _context.SaveChangesAsync();

            var response = new TradeInRequestResponseDto
            {
                Id = request.Id,
                UserId = request.UserId,
                Brand = request.Brand,
                Model = request.Model,
                ProductionYear = request.ProductionYear,
                Mileage = request.Mileage,
                ExpectedPrice = request.ExpectedPrice,
                Status = request.Status,
                CreatedAt = request.CreatedAt,
                ImageUrls = request.TradeImages
                    .Select(image => image.ImageUrl)
                    .ToList()
            };

            return CreatedAtAction(
                nameof(GetMyRequest),
                new { id = request.Id },
                response
            );
        }

        // GET: api/tradeinrequests/my
        // 查詢目前會員自己的所有賣車申請
        [HttpGet("my")]
        public async Task<ActionResult<IEnumerable<TradeInRequestResponseDto>>>
            GetMyRequests()
        {
            var userId = GetCurrentUserId();

            if (userId == null)
            {
                return Unauthorized(new
                {
                    message = "無法取得目前登入會員的身分，請重新登入。"
                });
            }

            var requests = await _context.TradeInRequests
                .AsNoTracking()
                .Where(r => r.UserId == userId.Value)
                .Include(r => r.TradeImages)
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();

            var response = requests.Select(r =>
                new TradeInRequestResponseDto
                {
                    Id = r.Id,
                    UserId = r.UserId,
                    Brand = r.Brand,
                    Model = r.Model,
                    ProductionYear = r.ProductionYear,
                    Mileage = r.Mileage,
                    ExpectedPrice = r.ExpectedPrice,
                    Status = r.Status,
                    CreatedAt = r.CreatedAt,
                    ImageUrls = r.TradeImages
                        .Select(image => image.ImageUrl)
                        .ToList()
                }).ToList();

            return Ok(response);
        }

        // GET: api/tradeinrequests/1
        // 查詢目前會員自己的單筆申請
        [HttpGet("{id:int}")]
        public async Task<ActionResult<TradeInRequestResponseDto>>
            GetMyRequest(int id)
        {
            var userId = GetCurrentUserId();

            if (userId == null)
            {
                return Unauthorized(new
                {
                    message = "無法取得目前登入會員的身分，請重新登入。"
                });
            }

            var request = await _context.TradeInRequests
                .AsNoTracking()
                .Include(r => r.TradeImages)
                .FirstOrDefaultAsync(r =>
                    r.Id == id && r.UserId == userId.Value);

            // 不存在或不屬於目前會員，都回傳 404
            if (request == null)
            {
                return NotFound(new
                {
                    message = "找不到這筆賣車申請。"
                });
            }

            var response = new TradeInRequestResponseDto
            {
                Id = request.Id,
                UserId = request.UserId,
                Brand = request.Brand,
                Model = request.Model,
                ProductionYear = request.ProductionYear,
                Mileage = request.Mileage,
                ExpectedPrice = request.ExpectedPrice,
                Status = request.Status,
                CreatedAt = request.CreatedAt,
                ImageUrls = request.TradeImages
                    .Select(image => image.ImageUrl)
                    .ToList()
            };

            return Ok(response);
        }
        // PUT: api/tradeinrequests/{id}
        [HttpPut("{id:int}")]
        public async Task<ActionResult<TradeInRequestResponseDto>>
            Update(int id, [FromBody] CreateTradeInRequestDto dto)
        {
            var userId = GetCurrentUserId();

            if (userId == null)
            {
                return Unauthorized(new
                {
                    message = "無法取得目前登入會員的身分。"
                });
            }

            var request = await _context.TradeInRequests
                .Include(r => r.TradeImages)
                .FirstOrDefaultAsync(r =>
                    r.Id == id && r.UserId == userId.Value);

            if (request == null)
            {
                return NotFound(new
                {
                    message = "找不到這筆賣車申請。"
                });
            }

            if (request.Status != "待審核")
            {
                return BadRequest(new
                {
                    message = "只有待審核的申請可以修改。"
                });
            }

            var imageUrls = dto.ImageUrls ?? new List<string>();

            if (imageUrls.Count > 10)
            {
                return BadRequest(new
                {
                    message = "車輛照片最多只能提供 10 張。"
                });
            }

            if (imageUrls.Any(url =>
                string.IsNullOrWhiteSpace(url) ||
                url.Trim().Length > 255))
            {
                return BadRequest(new
                {
                    message = "圖片路徑不可為空，且不可超過 255 個字元。"
                });
            }

            // 更新車輛資料
            request.Brand = dto.Brand.Trim();
            request.Model = dto.Model.Trim();
            request.ProductionYear = dto.ProductionYear;
            request.Mileage = dto.Mileage;
            request.ExpectedPrice = dto.ExpectedPrice;

            // 更新圖片：先移除舊紀錄，再加入新圖片
            _context.TradeImages.RemoveRange(request.TradeImages);

            request.TradeImages.Clear();

            foreach (var url in imageUrls)
            {
                request.TradeImages.Add(new TradeImage
                {
                    ImageUrl = url.Trim(),
                    CreatedAt = DateTime.Now
                });
            }

            await _context.SaveChangesAsync();

            var response = new TradeInRequestResponseDto
            {
                Id = request.Id,
                UserId = request.UserId,
                Brand = request.Brand,
                Model = request.Model,
                ProductionYear = request.ProductionYear,
                Mileage = request.Mileage,
                ExpectedPrice = request.ExpectedPrice,
                Status = request.Status,
                CreatedAt = request.CreatedAt,
                ImageUrls = request.TradeImages
                    .Select(image => image.ImageUrl)
                    .ToList()
            };

            return Ok(response);
        }
        // DELETE: api/tradeinrequests/{id}
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var userId = GetCurrentUserId();

            if (userId == null)
            {
                return Unauthorized(new
                {
                    message = "無法取得目前登入會員的身分。"
                });
            }

            var request = await _context.TradeInRequests
                .Include(r => r.TradeImages)
                .FirstOrDefaultAsync(r =>
                    r.Id == id && r.UserId == userId.Value);

            if (request == null)
            {
                return NotFound(new
                {
                    message = "找不到這筆賣車申請。"
                });
            }

            if (request.Status != "待審核")
            {
                return BadRequest(new
                {
                    message = "只有待審核的申請可以取消。"
                });
            }

            _context.TradeInRequests.Remove(request);

            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "賣車申請已成功取消。"
            });
        }
    }
}
