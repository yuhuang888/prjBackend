
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using prjBackend.Data;
using prjBackend.Data.Entities;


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
        public async Task<IActionResult> CreateCar([FromBody] Car car)
        {
            _context.Cars.Add(car);

            await _context.SaveChangesAsync();

            return CreatedAtAction(
                nameof(GetCars),
                new { id = car.Id },
                car
            );
        }

        // PUT: api/cars/5
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateCar(int id, [FromBody] Car updatedCar)
        {
            var car = await _context.Cars.FindAsync(id);

            if (car == null)
            {
                return NotFound(new { message = "找不到這台汽車" });
            }

            car.BranchId = updatedCar.BranchId;
            car.Brand = updatedCar.Brand;
            car.Model = updatedCar.Model;
            car.ProductionYear = updatedCar.ProductionYear;
            car.Mileage = updatedCar.Mileage;
            car.Displacement = updatedCar.Displacement;
            car.SellingPrice = updatedCar.SellingPrice;
            car.CostPrice = updatedCar.CostPrice;
            car.Status = updatedCar.Status;
            car.Description = updatedCar.Description;
            car.Color = updatedCar.Color;
            car.DriveTrain = updatedCar.DriveTrain;
            car.VehicleType = updatedCar.VehicleType;
            car.Transmission = updatedCar.Transmission;
            car.FuelType = updatedCar.FuelType;
            car.DoorCount = updatedCar.DoorCount;
            car.SeatCapacity = updatedCar.SeatCapacity;

            await _context.SaveChangesAsync();

            return Ok(car);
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
