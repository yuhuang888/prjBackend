using System;
using System.Collections.Generic;

namespace prjBackend.Data.Entities;

public partial class TradeInRequest
{
    public int Id { get; set; }

    public int UserId { get; set; }

    public string Brand { get; set; } = null!;

    public string Model { get; set; } = null!;

    public int ProductionYear { get; set; }

    public int Mileage { get; set; }

    public decimal ExpectedPrice { get; set; }

    public string Status { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    public virtual ICollection<TradeImage> TradeImages { get; set; } = new List<TradeImage>();

    public virtual User User { get; set; } = null!;
}
