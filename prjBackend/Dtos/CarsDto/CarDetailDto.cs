namespace prjBackend.Dtos.CarsDto
{
    public class CarDetailDto
    {
        public int Id { get; set; }
        public int BranchId { get; set; }

        public string Brand { get; set; } = string.Empty;
        public string Model { get; set; } = string.Empty;

        public int ProductionYear { get; set; }
        public int Mileage { get; set; }
        public int Displacement { get; set; }

        public decimal SellingPrice { get; set; }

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

        // 分店完整資訊
        public CarDetailBranchDto? Branch { get; set; }

        // 汽車全部圖片
        public List<CarDetailImageDto> Images { get; set; }
            = new List<CarDetailImageDto>();
    }

    public class CarDetailBranchDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string? GoogleMap { get; set; }
        public string? Detail { get; set; }
    }

    public class CarDetailImageDto
    {
        public int Id { get; set; }
        public string ImageUrl { get; set; } = string.Empty;
        public bool IsPrimary { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}