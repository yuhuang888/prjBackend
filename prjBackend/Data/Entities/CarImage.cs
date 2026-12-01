using System;
using System.Collections.Generic;

namespace prjBackend.Data.Entities;

public partial class CarImage
{
    public int Id { get; set; }

    public int CarId { get; set; }

    public string ImageUrl { get; set; } = null!;

    public bool IsPrimary { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual Car Car { get; set; } = null!;
}
