namespace prjBackend.DTOs
{
    public class CarCardDto
    {
        // Cars：車輛基本資料
        public int Id { get; set; }
        public string Brand { get; set; } = string.Empty;
        public string Model { get; set; } = string.Empty;
        public int ProductionYear { get; set; }
        public int Mileage { get; set; }
        public int Displacement { get; set; }
        public decimal SellingPrice { get; set; }

        public string? Color { get; set; }
        public string? DriveTrain { get; set; }
        public string? VehicleType { get; set; }
        public string? Transmission { get; set; }
        public string? FuelType { get; set; }
        public string? DoorCount { get; set; }
        public string? SeatCapacity { get; set; }

        // Branches：分店資訊
        public int BranchId { get; set; }
        public string BranchName { get; set; } = string.Empty;
        public string BranchAddress { get; set; } = string.Empty;
        public string BranchPhone { get; set; } = string.Empty;

        // CarImages：多張照片
        public List<CarCardImageDto> Images { get; set; } = new();
    }

    public class CarCardImageDto
    {
        public int Id { get; set; }
        public string ImageUrl { get; set; } = string.Empty;
        public bool IsPrimary { get; set; }
    }
}
