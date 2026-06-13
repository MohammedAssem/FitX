using System;
using System.Collections.Generic;

namespace FitX.Domain.Entities;

public partial class Notification
{
    public long Id { get; set; }

    public long UserId { get; set; }

    public string? Title { get; set; }

    public string? Body { get; set; }

    public bool IsRead { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual Users User { get; set; } = null!;
}

