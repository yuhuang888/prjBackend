namespace prjBackend.Dtos.CarsDto
{
    public class CarListDto
    {
        public int Id { get; set; }
        public int BranchId { get; set; }
        public string BranchName { get; set; } = string.Empty;

        public string Brand { get; set; } = string.Empty;
        public string Model { get; set; } = string.Empty;
        public int ProductionYear { get; set; }
        public int Mileage { get; set; }
        public int Displacement { get; set; }
        public decimal SellingPrice { get; set; }

        public string? Color { get; set; }
        public string? DriveTrain { get; set; }
        public string? VehicleType { get; set; }
        public string? FuelType { get; set; }
        public string? Transmission { get; set; }
        public string? DoorCount { get; set; }

        // 對應前端的 car.seats
        public int Seats { get; set; }

        public string Status { get; set; } = string.Empty;
        public string? Description { get; set; }

        // 主圖及所有圖片網址
        public string? ImageUrl { get; set; }
        public List<string> Images { get; set; } = new();
    }
}