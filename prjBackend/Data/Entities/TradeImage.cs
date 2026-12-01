using System;
using System.Collections.Generic;

namespace prjBackend.Data.Entities;

public partial class TradeImage
{
    public int Id { get; set; }

    public int TradeInRequestId { get; set; }

    public string ImageUrl { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    public virtual TradeInRequest TradeInRequest { get; set; } = null!;
}
