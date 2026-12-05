using System.ComponentModel.DataAnnotations;

namespace prjBackend.Dtos.CarsDto
{
    public class CarsDto
    {
        public int Id { get; set; }

        [Range(1, int.MaxValue)]
        public int BranchId { get; set; }

        [Required]
        public string Brand { get; set; } = string.Empty;

        [Required]
        public string Model { get; set; } = string.Empty;

        [Range(1900, 2100)]
        public int ProductionYear { get; set; }

        [Range(0, int.MaxValue)]
        public int Mileage { get; set; }

        [Range(0, int.MaxValue)]
        public int Displacement { get; set; }

        [Range(typeof(decimal), "0", "999999999999")]
        public decimal SellingPrice { get; set; }

        [Range(typeof(decimal), "0", "999999999999")]
        public decimal CostPrice { get; set; }

        [Required]
        public string Status { get; set; } = string.Empty;

        public string? Description { get; set; }

        public DateTime CreatedAt { get; set; }

        public string? Color { get; set; }

        public string? DriveTrain { get; set; }

        public string? VehicleType { get; set; }

        public string? Transmission { get; set; }

        public string? FuelType { get; set; }

        public string? DoorCount { get; set; }

        public string? SeatCapacity { get; set; }
    }
}
