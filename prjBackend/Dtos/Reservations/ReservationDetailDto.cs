
namespace prjBackend.DTOs.Reservations
{
    public class ReservationDetailDto
    {
        public int Id { get; set; }

        public int CarId { get; set; }

        public string CarName { get; set; } = string.Empty;

        // 新增：車輛年份
        public int ProductionYear { get; set; }

        // 新增：車輛主圖網址
        public string? ImageUrl { get; set; }

        public string BranchName { get; set; } = string.Empty;

        public string MemberName { get; set; } = string.Empty;

        public string Phone { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        public DateTime ReservationDate { get; set; }

        public string Status { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; }
    }
}
