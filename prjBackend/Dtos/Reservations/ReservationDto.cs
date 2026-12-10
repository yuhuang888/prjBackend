namespace prjBackend.DTOs.Reservations
{
    public class ReservationDto
    {
        public int Id { get; set; }

        public int CarId { get; set; }

        public int UserId { get; set; }

        public DateTime ReservationDate { get; set; }

        public string Status { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; }
    }
}