
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using prjBackend.Data;
using prjBackend.Data.Entities;

namespace prjBackend.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class TradeInRequestsController : ControllerBase
    {
        private readonly AppDbContext _context;

        public TradeInRequestsController(AppDbContext context)
        {
            _context = context;
        }

        // GET: api/tradeinrequests
        [HttpGet]
        public async Task<IActionResult> GetTradeInRequests()
        {
            var requests = await _context.TradeInRequests
                .AsNoTracking()
                .ToListAsync();

            return Ok(requests);
        }

        // POST: api/tradeinrequests
        [HttpPost]
        public async Task<IActionResult> CreateTradeInRequest(
            [FromBody] TradeInRequest request)
        {
            _context.TradeInRequests.Add(request);

            await _context.SaveChangesAsync();

            return CreatedAtAction(
                nameof(GetTradeInRequests),
                new { id = request.Id },
                request);
        }
        // PUT: api/tradeinrequests/5
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateTradeInRequest(
            int id,
            [FromBody] TradeInRequest updatedRequest)
        {
            var request = await _context.TradeInRequests.FindAsync(id);

            if (request == null)
            {
                return NotFound();
            }

            request.UserId = updatedRequest.UserId;
            request.Brand = updatedRequest.Brand;
            request.Model = updatedRequest.Model;
            request.ProductionYear = updatedRequest.ProductionYear;
            request.Mileage = updatedRequest.Mileage;
            request.ExpectedPrice = updatedRequest.ExpectedPrice;
            request.Status = updatedRequest.Status;

            await _context.SaveChangesAsync();

            return Ok(request);
        }
        // DELETE: api/tradeinrequests/5
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteTradeInRequest(int id)
        {
            var request = await _context.TradeInRequests.FindAsync(id);

            if (request == null)
            {
                return NotFound();
            }

            _context.TradeInRequests.Remove(request);
            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "換車估價申請刪除成功"
            });
        }


    }
}
