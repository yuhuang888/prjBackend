
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using prjBackend.Data;
using prjBackend.Data.Entities;

namespace prjBackend.Controllers
//喜愛功能只有查新刪
{
    [Route("api/[controller]")]
    [ApiController]
    public class UserFavoritesController : ControllerBase
    {
        private readonly AppDbContext _context;

        public UserFavoritesController(AppDbContext context)
        {
            _context = context;
        }

        // GET: api/userfavorites
        [HttpGet]
        public async Task<IActionResult> GetUserFavorites()
        {
            var favorites = await _context.UserFavorites
                .AsNoTracking()
                .ToListAsync();

            return Ok(favorites);
        }

        // POST: api/userfavorites
        [HttpPost]
        public async Task<IActionResult> CreateUserFavorite(
            [FromBody] UserFavorite favorite)
        {
            _context.UserFavorites.Add(favorite);

            await _context.SaveChangesAsync();

            return Ok(favorite);
        }

        // DELETE: api/userfavorites/{userId}/{carId}
        [HttpDelete("{userId}/{carId}")]
        public async Task<IActionResult> DeleteUserFavorite(
            int userId,
            int carId)
        {
            var favorite = await _context.UserFavorites.FindAsync(
                userId, carId);

            if (favorite == null)
            {
                return NotFound();
            }

            _context.UserFavorites.Remove(favorite);
            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "收藏刪除成功"
            });
        }


    }
}
