
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using prjBackend.Data;
using prjBackend.Data.Entities;

namespace prjBackend.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class SalesRecordsController : ControllerBase
    {
        private readonly AppDbContext _context;

        public SalesRecordsController(AppDbContext context)
        {
            _context = context;
        }

        // GET: api/salesrecords
        [HttpGet]
        public async Task<IActionResult> GetSalesRecords()
        {
            var salesRecords = await _context.SalesRecords
                .AsNoTracking()
                .ToListAsync();

            return Ok(salesRecords);
        }

        // POST: api/salesrecords
        [HttpPost]
        public async Task<IActionResult> CreateSalesRecord(
            [FromBody] SalesRecord salesRecord)
        {
            _context.SalesRecords.Add(salesRecord);

            await _context.SaveChangesAsync();

            return CreatedAtAction(
                nameof(GetSalesRecords),
                new { id = salesRecord.Id },
                salesRecord);
        }

        // PUT: api/salesrecords/1
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateSalesRecord(
            int id,
            [FromBody] SalesRecord updatedSalesRecord)
        {
            var salesRecord = await _context.SalesRecords.FindAsync(id);

            if (salesRecord == null)
            {
                return NotFound(new { message = "找不到這筆銷售紀錄" });
            }

            salesRecord.CarId = updatedSalesRecord.CarId;
            salesRecord.UserId = updatedSalesRecord.UserId;
            salesRecord.FinalPrice = updatedSalesRecord.FinalPrice;

            await _context.SaveChangesAsync();

            return Ok(salesRecord);
        }

        // DELETE: api/salesrecords/1
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteSalesRecord(int id)
        {
            var salesRecord = await _context.SalesRecords.FindAsync(id);

            if (salesRecord == null)
            {
                return NotFound(new { message = "找不到這筆銷售紀錄" });
            }

            _context.SalesRecords.Remove(salesRecord);

            await _context.SaveChangesAsync();

            return Ok(new { message = "銷售紀錄刪除成功" });
        }



    }
}

