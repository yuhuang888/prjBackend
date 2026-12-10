using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using prjBackend.Data;
using prjBackend.Data.Entities;
using prjBackend.DTOs.Reservations;

namespace prjBackend.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class ReservationsController : ControllerBase
    {
        private readonly AppDbContext _context;

        public ReservationsController(AppDbContext context)
        {
            _context = context;
        }

        // 從 JWT Token 取得登入會員的 ID
        private int? GetCurrentUserId()
        {
            var userIdClaim =
                User.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? User.FindFirstValue("userId")
                ?? User.FindFirstValue("sub");

            if (int.TryParse(userIdClaim, out int userId))
            {
                return userId;
            }

            return null;
        }
        //測試用
        //// 僅供本機測試，測試完成後要恢復 JWT 版本
        //private int? GetCurrentUserId()
        //{
        //    return 1; // 使用資料庫中實際存在的會員 ID
        //}

        // POST: api/reservations
        // 新增預約賞車
        [HttpPost]
        public async Task<ActionResult<ReservationDetailDto>> Create(
            [FromBody] ReservationCreateDto dto)
        {
            var userId = GetCurrentUserId();

            if (userId == null)
            {
                return Unauthorized(new
                {
                    message = "無法取得登入會員身分，請重新登入"
                });
            }

            if (!dto.ReservationDate.HasValue ||
                dto.ReservationDate.Value <= DateTime.Now)
            {
                return BadRequest(new
                {
                    message = "請選擇有效的未來預約時間"
                });
            }

            // 查詢車輛與分店
            var car = await (
                from c in _context.Cars.AsNoTracking()
                join b in _context.Branches.AsNoTracking()
                    on c.BranchId equals b.Id
                where c.Id == dto.CarId
                select new
                {
                    c.Id,
                    c.Brand,
                    c.Model,
                    c.ProductionYear,
                    c.Status,
                    BranchName = b.Name,
                    // 優先取得主圖，沒有主圖時再取其他圖片
                    ImageUrl = _context.CarImages
                        .Where(i => i.CarId == c.Id)
                        .OrderByDescending(i => i.IsPrimary)
                        .ThenBy(i => i.Id)
                        .Select(i => (string?)i.ImageUrl)
                        .FirstOrDefault()
                }
            ).FirstOrDefaultAsync();

            if (car == null)
            {
                return NotFound(new
                {
                    message = "找不到這台車輛"
                });
            }

            if (car.Status != "上架中")
            {
                return BadRequest(new
                {
                    message = "此車輛目前未上架，無法預約"
                });
            }

            // 確認登入會員仍存在
            var member = await _context.Users
                .AsNoTracking()
                .Where(u => u.Id == userId.Value)
                .Select(u => new
                {
                    u.Name,
                    u.Phone,
                    u.Email
                })
                .FirstOrDefaultAsync();

            if (member == null)
            {
                return Unauthorized(new
                {
                    message = "會員資料不存在，請重新登入"
                });
            }

            var reservation = new Reservation
            {
                CarId = car.Id,
                UserId = userId.Value,
                ReservationDate = dto.ReservationDate.Value,
                Status = "待確認",
                CreatedAt = DateTime.Now
            };

            _context.Reservations.Add(reservation);

            await _context.SaveChangesAsync();

            var result = new ReservationDetailDto
            {
                Id = reservation.Id,
                CarId = car.Id,
                CarName = $"{car.Brand} {car.Model}",
                // 新增
                ProductionYear = car.ProductionYear,
                ImageUrl = car.ImageUrl,
                BranchName = car.BranchName,
                MemberName = member.Name,
                Phone = member.Phone ?? string.Empty,
                Email = member.Email,
                ReservationDate = reservation.ReservationDate,
                Status = reservation.Status,
                CreatedAt = reservation.CreatedAt
            };

            return CreatedAtAction(
                nameof(GetById),
                new { id = reservation.Id },
                result
            );
        }

        // GET: api/reservations/my
        // 查詢目前登入會員的預約紀錄
        [HttpGet("my")]
        public async Task<ActionResult<IEnumerable<ReservationDetailDto>>>
            GetMyReservations()
        {
            var userId = GetCurrentUserId();

            if (userId == null)
            {
                return Unauthorized(new
                {
                    message = "無法取得登入會員身分"
                });
            }

            var reservations = await (
                from r in _context.Reservations.AsNoTracking()
                join c in _context.Cars.AsNoTracking()
                    on r.CarId equals c.Id
                join b in _context.Branches.AsNoTracking()
                    on c.BranchId equals b.Id
                join u in _context.Users.AsNoTracking()
                    on r.UserId equals u.Id
                where r.UserId == userId.Value
                orderby r.CreatedAt descending
                select new ReservationDetailDto
                {
                    Id = r.Id,
                    CarId = r.CarId,
                    CarName = c.Brand + " " + c.Model,
                    // 新增：車輛年份
                    ProductionYear = c.ProductionYear,

                    // 新增：取得車輛主圖
                    ImageUrl = _context.CarImages
                        .Where(i => i.CarId == c.Id)
                        .OrderByDescending(i => i.IsPrimary)
                        .ThenBy(i => i.Id)
                        .Select(i => (string?)i.ImageUrl)
                        .FirstOrDefault(),
                    BranchName = b.Name,
                    MemberName = u.Name,
                    Phone = u.Phone ?? string.Empty,
                    Email = u.Email,
                    ReservationDate = r.ReservationDate,
                    Status = r.Status,
                    CreatedAt = r.CreatedAt
                }
            ).ToListAsync();

            return Ok(reservations);
        }

        // GET: api/reservations/1
        // 查詢單筆預約，只能查詢自己的
        [HttpGet("{id:int}")]
        public async Task<ActionResult<ReservationDetailDto>> GetById(int id)
        {
            var userId = GetCurrentUserId();

            if (userId == null)
            {
                return Unauthorized();
            }

            var reservation = await (
                from r in _context.Reservations.AsNoTracking()
                join c in _context.Cars.AsNoTracking()
                    on r.CarId equals c.Id
                join b in _context.Branches.AsNoTracking()
                    on c.BranchId equals b.Id
                join u in _context.Users.AsNoTracking()
                    on r.UserId equals u.Id
                where r.Id == id && r.UserId == userId.Value
                select new ReservationDetailDto
                {
                    Id = r.Id,
                    CarId = r.CarId,
                    CarName = c.Brand + " " + c.Model,
                    ProductionYear = c.ProductionYear,

                    ImageUrl = _context.CarImages
                        .Where(i => i.CarId == c.Id)
                        .OrderByDescending(i => i.IsPrimary)
                        .ThenBy(i => i.Id)
                        .Select(i => (string?)i.ImageUrl)
                        .FirstOrDefault(),
                    BranchName = b.Name,
                    MemberName = u.Name,
                    Phone = u.Phone ?? string.Empty,
                    Email = u.Email,
                    ReservationDate = r.ReservationDate,
                    Status = r.Status,
                    CreatedAt = r.CreatedAt
                }
            ).FirstOrDefaultAsync();

            if (reservation == null)
            {
                return NotFound(new
                {
                    message = "找不到這筆預約，或你沒有查看權限"
                });
            }

            return Ok(reservation);
        }

        // PUT: api/reservations/1/cancel
        // 取消自己的預約
        [HttpPut("{id:int}/cancel")]
        public async Task<IActionResult> Cancel(int id)
        {
            var userId = GetCurrentUserId();

            if (userId == null)
            {
                return Unauthorized();
            }

            var reservation = await _context.Reservations
                .FirstOrDefaultAsync(r =>
                    r.Id == id && r.UserId == userId.Value);

            if (reservation == null)
            {
                return NotFound(new
                {
                    message = "找不到這筆預約，或你沒有操作權限"
                });
            }

            if (reservation.Status != "待確認")
            {
                return BadRequest(new
                {
                    message = "目前預約狀態無法取消"
                });
            }

            reservation.Status = "已取消";

            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "預約已取消",
                reservationId = reservation.Id,
                status = reservation.Status
            });
        }
    }
}