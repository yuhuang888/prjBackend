using System.ComponentModel.DataAnnotations;

namespace prjBackend.DTOs.Reservations
{
    public class ReservationCreateDto
    {
        [Range(1, int.MaxValue)]
        public int CarId { get; set; }

        [Required]
        public DateTime? ReservationDate { get; set; }
    }
}