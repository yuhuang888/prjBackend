
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using prjBackend.Data;
using prjBackend.Data.Entities;

namespace prjBackend.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ReservationsController : ControllerBase
    {
        private readonly AppDbContext _context;

        public ReservationsController(AppDbContext context)
        {
            _context = context;
        }

        // GET: api/reservations
        [HttpGet]
        public async Task<IActionResult> GetReservations()
        {
            var reservations = await _context.Reservations
                .AsNoTracking()
                .ToListAsync();

            return Ok(reservations);
        }

        // POST: api/reservations
        [HttpPost]
        public async Task<IActionResult> CreateReservation(
            [FromBody] Reservation reservation)
        {
            _context.Reservations.Add(reservation);

            await _context.SaveChangesAsync();

            return CreatedAtAction(
                nameof(GetReservations),
                new { id = reservation.Id },
                reservation
            );
        }

        // PUT: api/reservations/1
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateReservation(
            int id,
            [FromBody] Reservation updatedReservation)
        {
            var reservation = await _context.Reservations.FindAsync(id);

            if (reservation == null)
            {
                return NotFound(new { message = "找不到這筆預約紀錄" });
            }

            reservation.CarId = updatedReservation.CarId;
            reservation.UserId = updatedReservation.UserId;
            reservation.ReservationDate = updatedReservation.ReservationDate;
            reservation.Status = updatedReservation.Status;

            await _context.SaveChangesAsync();

            return Ok(reservation);
        }

        // DELETE: api/reservations/1
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteReservation(int id)
        {
            var reservation = await _context.Reservations.FindAsync(id);

            if (reservation == null)
            {
                return NotFound(new { message = "找不到這筆預約紀錄" });
            }

            _context.Reservations.Remove(reservation);

            await _context.SaveChangesAsync();

            return Ok(new { message = "預約紀錄刪除成功" });
        }



    }
}
