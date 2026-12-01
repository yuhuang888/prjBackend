using System;
using System.Collections.Generic;

namespace prjBackend.Data.Entities;

public partial class Car
{
    public int Id { get; set; }

    public int BranchId { get; set; }

    public string Brand { get; set; } = null!;

    public string Model { get; set; } = null!;

    public int ProductionYear { get; set; }

    public int Mileage { get; set; }

    public int Displacement { get; set; }

    public decimal SellingPrice { get; set; }

    public decimal CostPrice { get; set; }

    public string Status { get; set; } = null!;

    public string? Description { get; set; }

    public DateTime CreatedAt { get; set; }

    public string? Color { get; set; }

    public string? DriveTrain { get; set; }

    public string? VehicleType { get; set; }

    public string? Transmission { get; set; }

    public string? FuelType { get; set; }

    public string? DoorCount { get; set; }

    public string? SeatCapacity { get; set; }

    public virtual Branch Branch { get; set; } = null!;

    public virtual ICollection<CarImage> CarImages { get; set; } = new List<CarImage>();

    public virtual ICollection<CarPost> CarPosts { get; set; } = new List<CarPost>();

    public virtual ICollection<Offer> Offers { get; set; } = new List<Offer>();

    public virtual ICollection<Order> Orders { get; set; } = new List<Order>();

    public virtual ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();

    public virtual ICollection<SalesRecord> SalesRecords { get; set; } = new List<SalesRecord>();

    public virtual ICollection<UserFavorite> UserFavorites { get; set; } = new List<UserFavorite>();
}
