using System;
using System.Collections.Generic;

namespace prjBackend.Data.Entities;

public partial class CarPostComment
{
    public int Id { get; set; }

    public int PostId { get; set; }

    public int UserId { get; set; }

    public string Content { get; set; } = null!;

    public int? ParentId { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual CarPost Post { get; set; } = null!;

    public virtual User User { get; set; } = null!;
}
