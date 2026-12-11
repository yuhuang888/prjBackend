
using System;
using System.ComponentModel.DataAnnotations;

namespace prjBackend.DTOs
{
    // 消費者新增議價時使用
    public class CreateOfferDto
    {
        [Required]
        public int CarId { get; set; }

        [Required]
        [Range(typeof(decimal), "0.01", "99999999.99")]
        public decimal OfferPrice { get; set; }
    }

    // API 回傳議價資料時使用
    public class OfferDto
    {
        public int Id { get; set; }

        public int CarId { get; set; }

        public int UserId { get; set; }

        public decimal OfferPrice { get; set; }

        public string Status { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; }

        public DateTime? UpdatedAt { get; set; }
    }
}

