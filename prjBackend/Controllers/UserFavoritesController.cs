
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using prjBackend.Data;
using prjBackend.Data.Entities;
using prjBackend.Services;
using prjBackend.Dtos.UserDto;

namespace prjBackend.Controllers
//喜愛功能只有查新刪
{
    [Route("api/[controller]")]
    [Authorize]
    [ApiController]
    public class UserFavoritesController : ControllerBase
    {
        private readonly UserFvServices _userFvServices;
        private readonly UserJwtServices _userJwtServices;
        private readonly AppDbContext _context;

        public UserFavoritesController(AppDbContext context, UserJwtServices userJwtServices, UserFvServices userFvServices)
        {
            _context = context;
            _userJwtServices = userJwtServices;
            _userFvServices = userFvServices;
        }

        // GET: api/userfavorites
        [HttpGet]
        public async Task<IActionResult> GetUserFavorites()
        {
            var userId = _userJwtServices.JGetId();
            
            if (userId == null)
                return Unauthorized();

            var favorites = await _userFvServices.GetFavoritesAsync(userId.Value);
            return Ok(favorites);
        }

        // POST: api/userfavorites
        [HttpPost]
        public async Task<IActionResult> AddFavorite([FromBody] UserFvDto param)
        {
            var userId = _userJwtServices.JGetId();
            if (userId == null)
                return Unauthorized();

            var success = await _userFvServices.CreateAsync(userId.Value, param);

            if (!success)
                return NotFound(new { detail = "找不到這台車輛。" });

            return NoContent();
        }

        // DELETE: api/userfavorites/{carId}
        [HttpDelete("{carId:int}")]
        public async Task<IActionResult> RemoveFavorite(int carId)
        {
            var userId = _userJwtServices.JGetId();

            if (userId == null)
                return Unauthorized();

            await _userFvServices.RemoveAsync(userId.Value, carId);

            return NoContent();
        }
    }
}
