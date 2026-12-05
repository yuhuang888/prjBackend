
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using prjBackend.Data;
using prjBackend.Data.Entities;

namespace prjBackend.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class CarImagesController : ControllerBase
    {
        private readonly AppDbContext _context;

        public CarImagesController(AppDbContext context)
        {
            _context = context;
        }

        // GET: api/carimages
        [HttpGet]
        public async Task<IActionResult> GetCarImages()
        {
            var images = await _context.CarImages
                .AsNoTracking()
                .ToListAsync();

            return Ok(images);
        }

        // POST: api/carimages
        [HttpPost]
        public async Task<IActionResult> CreateCarImage(
            [FromBody] CarImage carImage)
        {
            _context.CarImages.Add(carImage);

            await _context.SaveChangesAsync();

            return CreatedAtAction(
                nameof(GetCarImages),
                new { id = carImage.Id },
                carImage
            );
        }

        // PUT: api/carimages/1
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateCarImage(
            int id,
            [FromBody] CarImage updatedImage)
        {
            var carImage = await _context.CarImages.FindAsync(id);

            if (carImage == null)
            {
                return NotFound(new { message = "找不到這筆汽車圖片資料" });
            }

            carImage.CarId = updatedImage.CarId;
            carImage.ImageUrl = updatedImage.ImageUrl;
            carImage.IsPrimary = updatedImage.IsPrimary;

            await _context.SaveChangesAsync();

            return Ok(carImage);
        }

        // DELETE: api/carimages/1
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteCarImage(int id)
        {
            var carImage = await _context.CarImages.FindAsync(id);

            if (carImage == null)
            {
                return NotFound(new { message = "找不到這筆汽車圖片資料" });
            }

            _context.CarImages.Remove(carImage);

            await _context.SaveChangesAsync();

            return Ok(new { message = "汽車圖片刪除成功" });
        }



    }
}
