
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using prjBackend.Data;
using prjBackend.Data.Entities;
using prjBackend.Dtos;
using prjBackend.Dtos.CarsDto;
using prjBackend.DTOs;
using System.Linq;


namespace prjBackend.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class CarsController : ControllerBase
    {
        private readonly AppDbContext _context;

        public CarsController(AppDbContext context)
        {
            _context = context;
        }

        // GET: api/cars
        [HttpGet]
        public async Task<IActionResult> GetCars()
        {
            var cars = await _context.Cars
                .AsNoTracking()
                .ToListAsync();

            return Ok(cars);
        }

       

        // GET: api/cars/cards
        [HttpGet("cards")]
        public async Task<IActionResult> GetCarCards(
            [FromQuery] int page = 1,
            [FromQuery] int? branchId = null,
            [FromQuery] List<string>? brands = null,
            [FromQuery] decimal? minPrice = null,
            [FromQuery] decimal? maxPrice = null,
            [FromQuery] string? fuelType = null,
            [FromQuery] string? transmission = null,
            [FromQuery] int? seats = null,

            // 新增：出廠年份
            [FromQuery] int? minYear = null,
            [FromQuery] int? maxYear = null,

            // 新增：里程數
            [FromQuery] int? minMileage = null,
            [FromQuery] int? maxMileage = null,

            // 新增：車輛顏色
            [FromQuery] string? color = null,

            // 新增：關鍵字搜尋
            [FromQuery] string? keyword = null,

            // 新增：排序
            [FromQuery] string sortBy = "id",
            [FromQuery] string sortOrder = "asc")
        
        //這邊可以變換每頁顯示的數量
        {
            if (page < 1)
                page = 1;

            const int pageSize = 6;

            // 只查詢上架中的汽車
            var query = _context.Cars
                .AsNoTracking()
                .Where(car => car.Status == "上架中");

            // 1. 分店篩選
            if (branchId.HasValue)
            {
                query = query.Where(car => car.BranchId == branchId.Value);
            }

            // 2. 多品牌篩選
            if (brands != null && brands.Any())
            {
                var selectedBrands = brands
                    .Where(b => !string.IsNullOrWhiteSpace(b))
                    .Select(b => b.Trim())
                    .Distinct()
                    .ToList();

                if (selectedBrands.Any())
                {
                    query = query.Where(
                        car => selectedBrands.Contains(car.Brand));
                }
            }

            // 3. 售價範圍
            if (minPrice.HasValue)
            {
                query = query.Where(
                    car => car.SellingPrice >= minPrice.Value);
            }

            if (maxPrice.HasValue)
            {
                query = query.Where(
                    car => car.SellingPrice <= maxPrice.Value);
            }

            // 4. 燃料類型
            if (!string.IsNullOrWhiteSpace(fuelType))
            {
                query = query.Where(car => car.FuelType == fuelType.Trim());
            }

            // 5. 變速箱
            if (!string.IsNullOrWhiteSpace(transmission))
            {
                query = query.Where(
                    car => car.Transmission == transmission.Trim());
            }

            // 6. 座位數
            if (seats.HasValue)
            {
                var seatValue = seats.Value + "人";
                query = query.Where(car => car.SeatCapacity == seatValue);
            }

            // 7. 新增：出廠年份範圍
            if (minYear.HasValue)
            {
                query = query.Where(
                    car => car.ProductionYear >= minYear.Value);
            }

            if (maxYear.HasValue)
            {
                query = query.Where(
                    car => car.ProductionYear <= maxYear.Value);
            }

            // 8. 新增：里程數範圍
            if (minMileage.HasValue)
            {
                query = query.Where(
                    car => car.Mileage >= minMileage.Value);
            }

            if (maxMileage.HasValue)
            {
                query = query.Where(
                    car => car.Mileage <= maxMileage.Value);
            }

            // 9. 新增：車輛顏色（完全符合）
            if (!string.IsNullOrWhiteSpace(color))
            {
                var selectedColor = color.Trim();

                query = query.Where(
                    car => car.Color == selectedColor);
            }

            // 10. 新增：關鍵字搜尋
            // 搜尋品牌、車款、顏色、車種、燃料、變速箱及描述
            if (!string.IsNullOrWhiteSpace(keyword))
            {
                var searchKeyword = keyword.Trim();

                query = query.Where(car =>
                    car.Brand.Contains(searchKeyword) ||
                    car.Model.Contains(searchKeyword) ||
                    (car.Color != null &&
                     car.Color.Contains(searchKeyword)) ||
                    (car.VehicleType != null &&
                     car.VehicleType.Contains(searchKeyword)) ||
                    (car.FuelType != null &&
                     car.FuelType.Contains(searchKeyword)) ||
                    (car.Transmission != null &&
                     car.Transmission.Contains(searchKeyword)) ||
                    (car.Description != null &&
                     car.Description.Contains(searchKeyword))
                );
            }

            // 篩選完成後，先計算總筆數
            var totalCount = await query.CountAsync();

            var totalPages = (int)Math.Ceiling(
                totalCount / (double)pageSize);

            // 11. 排序
            var isDescending = sortOrder.Equals(
                "desc",
                StringComparison.OrdinalIgnoreCase
            );

            IOrderedQueryable<Car> orderedQuery;

            switch (sortBy.Trim().ToLowerInvariant())
            {
                case "price":
                    orderedQuery = isDescending
                        ? query.OrderByDescending(car => car.SellingPrice)
                        : query.OrderBy(car => car.SellingPrice);
                    break;

                case "year":
                    orderedQuery = isDescending
                        ? query.OrderByDescending(car => car.ProductionYear)
                        : query.OrderBy(car => car.ProductionYear);
                    break;

                case "mileage":
                    orderedQuery = isDescending
                        ? query.OrderByDescending(car => car.Mileage)
                        : query.OrderBy(car => car.Mileage);
                    break;

                case "brand":
                    orderedQuery = isDescending
                        ? query.OrderByDescending(car => car.Brand)
                        : query.OrderBy(car => car.Brand);
                    break;

                case "model":
                    orderedQuery = isDescending
                        ? query.OrderByDescending(car => car.Model)
                        : query.OrderBy(car => car.Model);
                    break;

                default:
                    orderedQuery = isDescending
                        ? query.OrderByDescending(car => car.Id)
                        : query.OrderBy(car => car.Id);
                    break;
            }

            // 同一排序值時，以 Id 作為次要排序
            orderedQuery = orderedQuery.ThenBy(car => car.Id);

            // 12. 分頁及 DTO 投影
            var cars = await orderedQuery
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(car => new CarCardDto
                {
                    Id = car.Id,
                    Brand = car.Brand,
                    Model = car.Model,
                    ProductionYear = car.ProductionYear,
                    Mileage = car.Mileage,
                    Displacement = car.Displacement,
                    SellingPrice = car.SellingPrice,
                    Color = car.Color,
                    DriveTrain = car.DriveTrain,
                    VehicleType = car.VehicleType,
                    Transmission = car.Transmission,
                    FuelType = car.FuelType,
                    DoorCount = car.DoorCount,
                    SeatCapacity = car.SeatCapacity,

                    BranchId = car.BranchId,
                    BranchName = _context.Branches
                        .Where(b => b.Id == car.BranchId)
                        .Select(b => b.Name)
                        .FirstOrDefault() ?? "",

                    BranchAddress = _context.Branches
                        .Where(b => b.Id == car.BranchId)
                        .Select(b => b.Address)
                        .FirstOrDefault() ?? "",

                    BranchPhone = _context.Branches
                        .Where(b => b.Id == car.BranchId)
                        .Select(b => b.Phone)
                        .FirstOrDefault() ?? "",

                    Images = _context.CarImages
                        .Where(img => img.CarId == car.Id)
                        .OrderByDescending(img => img.IsPrimary)
                        .ThenBy(img => img.Id)
                        .Select(img => new CarCardImageDto
                        {
                            Id = img.Id,
                            ImageUrl = img.ImageUrl,
                            IsPrimary = img.IsPrimary
                        })
                        .ToList()
                })
                .ToListAsync();

            return Ok(new
            {
                totalCount,
                page,
                pageSize,
                totalPages,
                data = cars
            });
        }

        // GET: api/cars/8
        // 取得單一上架汽車的詳細資料
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetCarDetail(int id)
        {
            var car = await _context.Cars
                .AsNoTracking()
                .Where(car =>
                    car.Id == id &&
                    car.Status == "上架中")
                .Select(car => new CarDetailDto
                {
                    Id = car.Id,
                    BranchId = car.BranchId,

                    Brand = car.Brand,
                    Model = car.Model,

                    ProductionYear = car.ProductionYear,
                    Mileage = car.Mileage,
                    Displacement = car.Displacement,

                    SellingPrice = car.SellingPrice,

                    Status = car.Status,
                    Description = car.Description,
                    CreatedAt = car.CreatedAt,

                    Color = car.Color,
                    DriveTrain = car.DriveTrain,
                    VehicleType = car.VehicleType,
                    Transmission = car.Transmission,
                    FuelType = car.FuelType,
                    DoorCount = car.DoorCount,
                    SeatCapacity = car.SeatCapacity,

                    // 分店資訊
                    Branch = _context.Branches
                        .Where(branch => branch.Id == car.BranchId)
                        .Select(branch => new CarDetailBranchDto
                        {
                            Id = branch.Id,
                            Name = branch.Name,
                            Address = branch.Address,
                            Phone = branch.Phone,
                            GoogleMap = branch.GoogleMap,
                            Detail = branch.Detail
                        })
                        .FirstOrDefault(),

                    // 所有圖片，主圖排在最前面
                    Images = _context.CarImages
                        .Where(image => image.CarId == car.Id)
                        .OrderByDescending(image => image.IsPrimary)
                        .ThenBy(image => image.Id)
                        .Select(image => new CarDetailImageDto
                        {
                            Id = image.Id,
                            ImageUrl = image.ImageUrl,
                            IsPrimary = image.IsPrimary,
                            CreatedAt = image.CreatedAt
                        })
                        .ToList()
                })
                .FirstOrDefaultAsync();

            if (car == null)
            {
                return NotFound(new
                {
                    message = "找不到這台汽車，或該汽車目前未上架"
                });
            }
    
            return Ok(car);
        }

        // POST: api/cars
        [HttpPost]
        public async Task<IActionResult> CreateCar([FromBody] CarsDto dto)
        {
            var car = new Car
            {
                BranchId = dto.BranchId,
                Brand = dto.Brand,
                Model = dto.Model,
                ProductionYear = dto.ProductionYear,
                Mileage = dto.Mileage,
                Displacement = dto.Displacement,
                SellingPrice = dto.SellingPrice,
                CostPrice = dto.CostPrice,
                Status = dto.Status,
                Description = dto.Description,
                CreatedAt = DateTime.UtcNow,
                Color = dto.Color,
                DriveTrain = dto.DriveTrain,
                VehicleType = dto.VehicleType,
                Transmission = dto.Transmission,
                FuelType = dto.FuelType,
                DoorCount = dto.DoorCount,
                SeatCapacity = dto.SeatCapacity
            };

            _context.Cars.Add(car);

            await _context.SaveChangesAsync();

            dto.Id = car.Id;
            dto.CreatedAt = car.CreatedAt;

            return Ok(dto);
        }

        // PUT: api/cars/5
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateCar(int id, [FromBody] CarsDto dto)
        {
            var car = await _context.Cars.FindAsync(id);

            if (car == null)
            {
                return NotFound(new { message = "找不到這台汽車" });
            }

            car.BranchId = dto.BranchId;
            car.Brand = dto.Brand;
            car.Model = dto.Model;
            car.ProductionYear = dto.ProductionYear;
            car.Mileage = dto.Mileage;
            car.Displacement = dto.Displacement;
            car.SellingPrice = dto.SellingPrice;
            car.CostPrice = dto.CostPrice;
            car.Status = dto.Status;
            car.Description = dto.Description;
            car.Color = dto.Color;
            car.DriveTrain = dto.DriveTrain;
            car.VehicleType = dto.VehicleType;
            car.Transmission = dto.Transmission;
            car.FuelType = dto.FuelType;
            car.DoorCount = dto.DoorCount;
            car.SeatCapacity = dto.SeatCapacity;

            await _context.SaveChangesAsync();

            return Ok(new CarsDto
            {
                Id = car.Id,
                BranchId = car.BranchId,
                Brand = car.Brand,
                Model = car.Model,
                ProductionYear = car.ProductionYear,
                Mileage = car.Mileage,
                Displacement = car.Displacement,
                SellingPrice = car.SellingPrice,
                CostPrice = car.CostPrice,
                Status = car.Status,
                Description = car.Description,
                CreatedAt = car.CreatedAt,
                Color = car.Color,
                DriveTrain = car.DriveTrain,
                VehicleType = car.VehicleType,
                Transmission = car.Transmission,
                FuelType = car.FuelType,
                DoorCount = car.DoorCount,
                SeatCapacity = car.SeatCapacity
            });
        }

        // DELETE: api/cars/5
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteCar(int id)
        {
            var car = await _context.Cars.FindAsync(id);

            if (car == null)
            {
                return NotFound(new { message = "找不到這台汽車" });
            }

            _context.Cars.Remove(car);

            await _context.SaveChangesAsync();

            return Ok(new { message = "汽車刪除成功" });
        }



    }
}
