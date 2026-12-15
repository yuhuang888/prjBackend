using System.ComponentModel.DataAnnotations;

namespace prjBackend.DTOs
{
    // 會員查看訂單時使用
    public class OrderDto
    {
        public int Id { get; set; }

        public string OrderNo { get; set; } = string.Empty;

        public int CarId { get; set; }

        public string Brand { get; set; } = string.Empty;

        public string Model { get; set; } = string.Empty;

        public int ProductionYear { get; set; }

        public string? ImageUrl { get; set; }

        public decimal DepositAmount { get; set; }

        public string PaymentStatus { get; set; } = string.Empty;

        public string PaymentMethod { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; }

        public DateTime? PaidAt { get; set; }
    }

    // 管理員更新付款狀態時使用
    public class UpdateOrderPaymentStatusDto
    {
        [Required]
        public string PaymentStatus { get; set; } = string.Empty;
    }
}