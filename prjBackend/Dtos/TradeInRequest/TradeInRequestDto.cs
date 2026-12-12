
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace prjBackend.DTOs
{
    // 會員提交賣車申請時使用
    public class CreateTradeInRequestDto
    {
        [Required]
        [StringLength(50)]
        public string Brand { get; set; } = string.Empty;

        [Required]
        [StringLength(50)]
        public string Model { get; set; } = string.Empty;

        [Range(1900, 2100)]
        public int ProductionYear { get; set; }

        [Range(0, int.MaxValue)]
        public int Mileage { get; set; }

        [Range(typeof(decimal), "0.01", "99999999.99")]
        public decimal ExpectedPrice { get; set; }

        // 第一階段先接收圖片 URL 或路徑
        public List<string> ImageUrls { get; set; } = new();
    }

    // API 回傳申請資料時使用
    public class TradeInRequestResponseDto
    {
        public int Id { get; set; }

        public int UserId { get; set; }

        public string Brand { get; set; } = string.Empty;

        public string Model { get; set; } = string.Empty;

        public int ProductionYear { get; set; }

        public int Mileage { get; set; }

        public decimal ExpectedPrice { get; set; }

        public string Status { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; }

        public List<string> ImageUrls { get; set; } = new();
    }
}
