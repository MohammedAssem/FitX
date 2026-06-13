using System;

namespace FitX.Domain.Entities;

public partial class PasswordResetToken
{
    public long Id { get; set; }
    public long UserId { get; set; }
    public string Token { get; set; } = null!;
    public DateTime ExpiresAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UsedAt { get; set; }
    public string? RequestIp { get; set; }

    public virtual Users User { get; set; } = null!;

    public bool IsExpired => DateTime.UtcNow >= ExpiresAt;
    public bool IsUsed => UsedAt.HasValue;
    public bool IsActive => !IsUsed && !IsExpired;
}
