namespace FitX.Domain.Entities;

/// <summary>
/// Single-use token confirming the user controls the email address they
/// registered with. Issued at register-time and on explicit "resend"
/// requests; consumed when the user clicks the link.
/// </summary>
public partial class EmailVerificationToken
{
    public long Id { get; set; }
    public long UserId { get; set; }
    public string Token { get; set; } = null!;
    public DateTime ExpiresAt { get; set; }
    public DateTime? UsedAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public string? CreatedByIp { get; set; }

    public virtual Users User { get; set; } = null!;

    public bool IsExpired => DateTime.UtcNow >= ExpiresAt;
    public bool IsConsumed => UsedAt.HasValue;
    public bool IsUsable => !IsExpired && !IsConsumed;
}
