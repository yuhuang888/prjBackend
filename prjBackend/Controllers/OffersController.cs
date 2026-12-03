
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using prjBackend.Data;
using prjBackend.Data.Entities;

namespace prjBackend.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class OffersController : ControllerBase
    {
        private readonly AppDbContext _context;

        public OffersController(AppDbContext context)
        {
            _context = context;
        }

        // GET: api/offers
        [HttpGet]
        public async Task<IActionResult> GetOffers()
        {
            var offers = await _context.Offers
                .AsNoTracking()
                .ToListAsync();

            return Ok(offers);
        }

        // POST: api/offers
        [HttpPost]
        public async Task<IActionResult> CreateOffer(
            [FromBody] Offer offer)
        {
            _context.Offers.Add(offer);

            await _context.SaveChangesAsync();

            return CreatedAtAction(
                nameof(GetOffers),
                new { id = offer.Id },
                offer);
        }

        // PUT: api/offers/1
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateOffer(
            int id,
            [FromBody] Offer updatedOffer)
        {
            var offer = await _context.Offers.FindAsync(id);

            if (offer == null)
            {
                return NotFound(new { message = "找不到這筆報價紀錄" });
            }

            offer.CarId = updatedOffer.CarId;
            offer.UserId = updatedOffer.UserId;
            offer.OfferPrice = updatedOffer.OfferPrice;
            offer.Status = updatedOffer.Status;
            offer.UpdatedAt = DateTime.Now;

            await _context.SaveChangesAsync();

            return Ok(offer);
        }

        // DELETE: api/offers/1
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteOffer(int id)
        {
            var offer = await _context.Offers.FindAsync(id);

            if (offer == null)
            {
                return NotFound(new { message = "找不到這筆報價紀錄" });
            }

            _context.Offers.Remove(offer);

            await _context.SaveChangesAsync();

            return Ok(new { message = "報價紀錄刪除成功" });
        }



    }
}
