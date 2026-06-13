using System;
using System.Collections.Generic;

namespace FitX.Domain.Entities;

public partial class Users
{
    public long Id { get; set; }

    public long GymId { get; set; }

    public string FullName { get; set; } = null!;

    public string PhoneNumber { get; set; } = null!;

    public string? Email { get; set; }

    public string PasswordHash { get; set; } = null!;

    public int Role { get; set; }

    public string? ProfileImageUrl { get; set; }

    public bool IsActive { get; set; }

    public DateTime CreatedAt { get; set; }

    // === Profile / fitness fields (FitDb 2026-05-16) ===
    public int? Age { get; set; }
    /// <summary>Centimetres. Whole-number column (<c>int</c>).</summary>
    public int? Height { get; set; }
    /// <summary>Kilograms. Whole-number column (<c>int</c>).</summary>
    public int? Weight { get; set; }
    /// <summary>Free-text or one of: Male / Female / Other / PreferNotToSay.</summary>
    public string? Gender { get; set; }
    /// <summary>Training target (e.g. Bulking, Cutting, Maintain, Strength).</summary>
    public string? Target { get; set; }
    /// <summary>Self-reported training experience (Beginner / Intermediate / Advanced / Pro).</summary>
    public string? LevelOfExperience { get; set; }

    // === Auth hardening (FitDb 2026-05-16) ===
    /// <summary>Consecutive failed login attempts since the last successful one.</summary>
    public int FailedLoginCount { get; set; }
    /// <summary>If set and &gt; <c>DateTime.UtcNow</c>, login attempts are refused with a "locked" error.</summary>
    public DateTime? LockoutUntil { get; set; }
    public DateTime? LastLoginAt { get; set; }
    public string? LastLoginIp { get; set; }
    /// <summary>Set the first time the user clicks the verification link in their welcome email.</summary>
    public DateTime? EmailVerifiedAt { get; set; }
    /// <summary>IANA timezone identifier ("UTC", "Africa/Cairo", "America/Los_Angeles", …).</summary>
    public string TimeZone { get; set; } = "UTC";

    public virtual Coach? Coach { get; set; }

    public virtual Gym Gym { get; set; } = null!;

    public virtual ICollection<Notification> Notifications { get; set; } = new List<Notification>();

    public virtual Trainee? Trainee { get; set; }
}

