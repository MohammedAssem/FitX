using System.ComponentModel.DataAnnotations;

namespace FitX.Application.DTOs.Auth;

public class LoginRequest
{
    [Required] public string EmailOrPhone { get; set; } = default!;
    [Required] public string Password { get; set; } = default!;
}

public class RegisterRequest
{
    [Required] public string FullName { get; set; } = default!;
    [Required] public string PhoneNumber { get; set; } = default!;
    [EmailAddress] public string? Email { get; set; }
    [Required, MinLength(6)] public string Password { get; set; } = default!;
    public string Role { get; set; } = "Trainee";
    public long GymId { get; set; }
    public string? ProfileImageUrl { get; set; }

    // Personal stats (written to dbo.Users)
    public int? Age { get; set; }
    public int? Height { get; set; }
    public int? Weight { get; set; }
    public string? Gender { get; set; }

    // Goals & experience (written to dbo.Users)
    public string? Target { get; set; }
    public string? LevelOfExperience { get; set; }

    // Coach role-specific (written to dbo.Coaches)
    public string? Bio { get; set; }
    public int? ExperienceYears { get; set; }
}

public class RefreshTokenRequest
{
    [Required] public string RefreshToken { get; set; } = default!;
}

public class ForgotPasswordRequest
{
    [Required] public string EmailOrPhone { get; set; } = default!;
}

public class ForgotPasswordResponse
{
    /// <summary>Always returns true to avoid leaking which accounts exist.</summary>
    public bool Ok { get; set; }
    /// <summary>Dev-only convenience: the token, returned in non-Production environments so you can test without email integration.</summary>
    public string? DevToken { get; set; }
}

public class ResetPasswordRequest
{
    [Required] public string Token { get; set; } = default!;
    [Required, MinLength(6)] public string NewPassword { get; set; } = default!;
}

public class AuthResponse
{
    public string AccessToken { get; set; } = default!;
    public string RefreshToken { get; set; } = default!;
    public DateTime ExpiresAt { get; set; }
    public UserDto User { get; set; } = default!;
}

public class UserDto
{
    public long Id { get; set; }
    public long GymId { get; set; }
    public string? GymName { get; set; }
    public string FullName { get; set; } = default!;
    public string PhoneNumber { get; set; } = default!;
    public string? Email { get; set; }
    public string? ProfileImageUrl { get; set; }
    public string Role { get; set; } = default!;
    public long? CoachId { get; set; }
    public long? TraineeId { get; set; }
    public bool IsActive { get; set; }

    // Profile / fitness fields surfaced to the client after login/register.
    public int? Age { get; set; }
    public int? Height { get; set; }
    public int? Weight { get; set; }
    public string? Gender { get; set; }
    public string? Target { get; set; }
    public string? LevelOfExperience { get; set; }
    public DateTime? EmailVerifiedAt { get; set; }
}
