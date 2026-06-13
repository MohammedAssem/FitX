using System.ComponentModel.DataAnnotations;

namespace FitX.Application.DTOs.Users;

public class ManagedUserDto
{
    public long Id { get; set; }
    public long GymId { get; set; }
    public string? GymName { get; set; }
    public string FullName { get; set; } = default!;
    public string PhoneNumber { get; set; } = default!;
    public string? Email { get; set; }
    public string? ProfileImageUrl { get; set; }
    public string Role { get; set; } = default!;
    public int RoleValue { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public long? CoachId { get; set; }
    public long? TraineeId { get; set; }
}

public class UserListQuery
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public string? Search { get; set; }
    public string? Role { get; set; }      // SuperAdmin | Admin | Coach | Trainee
    public bool? IsActive { get; set; }    // true = approved, false = pending
    public long? GymId { get; set; }       // SuperAdmin only
}

public class ChangeUserRoleRequest
{
    [Required] public string Role { get; set; } = default!;
}

public class SetUserActiveRequest
{
    public bool IsActive { get; set; }
}

public class UpdateUserRequest
{
    [Required, MaxLength(150)] public string FullName { get; set; } = default!;
    [Required, MaxLength(40)] public string PhoneNumber { get; set; } = default!;
    [EmailAddress, MaxLength(150)] public string? Email { get; set; }
    public string? ProfileImageUrl { get; set; }
    public bool IsActive { get; set; } = true;
}
