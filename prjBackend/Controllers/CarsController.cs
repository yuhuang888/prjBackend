
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using prjBackend.Data;
using prjBackend.Data.Entities;
using prjBackend.Dtos.CarsDto;
using prjBackend.Dtos;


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
