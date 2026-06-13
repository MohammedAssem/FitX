using FitX.Application.Common;
using FitX.Application.DTOs.Users;
using FitX.Application.Interfaces;
using FitX.Domain.Entities;
using FitX.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace FitX.Application.Services;

public interface IUserManagementService
{
    Task<PagedResult<ManagedUserDto>> GetUsersAsync(UserListQuery query, CancellationToken ct = default);
    Task<Result<ManagedUserDto>> GetByIdAsync(long id, CancellationToken ct = default);
    Task<Result<ManagedUserDto>> SetActiveAsync(long id, bool isActive, CancellationToken ct = default);
    Task<Result<ManagedUserDto>> ChangeRoleAsync(long id, string role, CancellationToken ct = default);
    Task<Result<ManagedUserDto>> UpdateProfilePhotoAsync(long id, string? photoUrl, CancellationToken ct = default);
    Task<Result<ManagedUserDto>> UpdateAsync(long id, UpdateUserRequest request, CancellationToken ct = default);
    Task<Result> DeleteAsync(long id, CancellationToken ct = default);
}

public class UserManagementService : IUserManagementService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _current;

    public UserManagementService(IApplicationDbContext db, ICurrentUserService current)
    {
        _db = db;
        _current = current;
    }

    public async Task<PagedResult<ManagedUserDto>> GetUsersAsync(UserListQuery query, CancellationToken ct = default)
    {
        var q = _db.Users.AsNoTracking().AsQueryable();

        // SuperAdmin can see all gyms (or filter by query.GymId).
        // Anyone else is scoped to their own gym.
        if (_current.Role == UserRole.SuperAdmin)
        {
            if (query.GymId.HasValue) q = q.Where(u => u.GymId == query.GymId);
        }
        else if (_current.GymId.HasValue)
        {
            q = q.Where(u => u.GymId == _current.GymId);
        }
        else
        {
            return PagedResult<ManagedUserDto>.Create(Array.Empty<ManagedUserDto>(), query.Page, query.PageSize, 0);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var s = query.Search.Trim();
            q = q.Where(u =>
                u.FullName.Contains(s) ||
                u.PhoneNumber.Contains(s) ||
                (u.Email != null && u.Email.Contains(s)));
        }
        if (!string.IsNullOrWhiteSpace(query.Role))
        {
            var roleInt = UserRole.ToInt(query.Role);
            q = q.Where(u => u.Role == roleInt);
        }
        if (query.IsActive.HasValue)
            q = q.Where(u => u.IsActive == query.IsActive.Value);

        var total = await q.CountAsync(ct);

        var items = await q
            .OrderByDescending(u => u.CreatedAt)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Include(u => u.Gym)
            .Include(u => u.Coach)
            .Include(u => u.Trainee)
            .Select(u => MapDto(u))
            .ToListAsync(ct);

        return PagedResult<ManagedUserDto>.Create(items, query.Page, query.PageSize, total);
    }

    public async Task<Result<ManagedUserDto>> GetByIdAsync(long id, CancellationToken ct = default)
    {
        var u = await LoadAsync(id, ct);
        if (u == null) return Result<ManagedUserDto>.Failure("User not found");
        if (!CanManage(u)) return Result<ManagedUserDto>.Failure("Access denied");
        return Result<ManagedUserDto>.Success(MapDto(u));
    }

    public async Task<Result<ManagedUserDto>> SetActiveAsync(long id, bool isActive, CancellationToken ct = default)
    {
        var u = await LoadAsync(id, ct);
        if (u == null) return Result<ManagedUserDto>.Failure("User not found");
        if (!CanManage(u)) return Result<ManagedUserDto>.Failure("Access denied");
        if (_current.UserId == u.Id && !isActive)
            return Result<ManagedUserDto>.Failure("You cannot deactivate yourself");

        u.IsActive = isActive;
        await _db.SaveChangesAsync(ct);
        return Result<ManagedUserDto>.Success(MapDto(u));
    }

    public async Task<Result<ManagedUserDto>> ChangeRoleAsync(long id, string role, CancellationToken ct = default)
    {
        if (!UserRole.All.Contains(role))
            return Result<ManagedUserDto>.Failure("Invalid role");

        var u = await LoadAsync(id, ct);
        if (u == null) return Result<ManagedUserDto>.Failure("User not found");
        if (!CanManage(u)) return Result<ManagedUserDto>.Failure("Access denied");

        // Only SuperAdmin can promote anyone to SuperAdmin or Admin.
        if ((role == UserRole.SuperAdmin || role == UserRole.Admin) && _current.Role != UserRole.SuperAdmin)
            return Result<ManagedUserDto>.Failure("Only SuperAdmin can assign Admin/SuperAdmin");

        var newRoleInt = UserRole.ToInt(role);
        if (u.Role == newRoleInt) return Result<ManagedUserDto>.Success(MapDto(u));

        // Sync Coach/Trainee 1:1 rows when role changes.
        if (role == UserRole.Coach && u.Coach == null)
        {
            _db.Coaches.Add(new Coach { GymId = u.GymId, UserId = u.Id, CreatedAt = DateTime.UtcNow });
        }
        else if (role == UserRole.Trainee && u.Trainee == null)
        {
            _db.Trainees.Add(new Trainee { GymId = u.GymId, UserId = u.Id, CreatedAt = DateTime.UtcNow });
        }

        u.Role = newRoleInt;
        await _db.SaveChangesAsync(ct);

        u = await LoadAsync(id, ct);
        return Result<ManagedUserDto>.Success(MapDto(u!));
    }

    public async Task<Result<ManagedUserDto>> UpdateProfilePhotoAsync(long id, string? photoUrl, CancellationToken ct = default)
    {
        var u = await LoadAsync(id, ct);
        if (u == null) return Result<ManagedUserDto>.Failure("User not found");

        // The user can update their own photo. Admin/SuperAdmin can update anyone in scope.
        var isSelf = _current.UserId == id;
        if (!isSelf && !CanManage(u))
            return Result<ManagedUserDto>.Failure("Access denied");

        u.ProfileImageUrl = string.IsNullOrWhiteSpace(photoUrl) ? null : photoUrl.Trim();
        await _db.SaveChangesAsync(ct);
        return Result<ManagedUserDto>.Success(MapDto(u));
    }

    public async Task<Result<ManagedUserDto>> UpdateAsync(long id, UpdateUserRequest request, CancellationToken ct = default)
    {
        var u = await LoadAsync(id, ct);
        if (u == null) return Result<ManagedUserDto>.Failure("User not found");
        if (!CanManage(u)) return Result<ManagedUserDto>.Failure("Access denied");

        if (string.IsNullOrWhiteSpace(request.FullName))
            return Result<ManagedUserDto>.Failure("Full name is required");
        if (string.IsNullOrWhiteSpace(request.PhoneNumber))
            return Result<ManagedUserDto>.Failure("Phone number is required");

        var phone = request.PhoneNumber.Trim();
        var email = string.IsNullOrWhiteSpace(request.Email) ? null : request.Email.Trim();

        // Uniqueness checks scoped to other users.
        if (await _db.Users.AnyAsync(x => x.Id != id && x.PhoneNumber == phone, ct))
            return Result<ManagedUserDto>.Failure("Phone number already in use");
        if (email != null && await _db.Users.AnyAsync(x => x.Id != id && x.Email == email, ct))
            return Result<ManagedUserDto>.Failure("Email already in use");

        u.FullName = request.FullName.Trim();
        u.PhoneNumber = phone;
        u.Email = email;
        u.ProfileImageUrl = string.IsNullOrWhiteSpace(request.ProfileImageUrl) ? null : request.ProfileImageUrl.Trim();

        // Self-deactivation guard.
        if (_current.UserId == u.Id && !request.IsActive)
            return Result<ManagedUserDto>.Failure("You cannot deactivate yourself");
        u.IsActive = request.IsActive;

        await _db.SaveChangesAsync(ct);
        return Result<ManagedUserDto>.Success(MapDto(u));
    }

    public async Task<Result> DeleteAsync(long id, CancellationToken ct = default)
    {
        var u = await LoadAsync(id, ct);
        if (u == null) return Result.Failure("User not found");
        if (!CanManage(u)) return Result.Failure("Access denied");
        if (_current.UserId == u.Id)
            return Result.Failure("You cannot delete yourself");

        // Refuse delete when the user has any operational data attached.
        if (u.Coach != null)
        {
            if (await _db.WorkoutPlans.AnyAsync(p => p.CoachId == u.Coach.Id, ct))
                return Result.Failure("Cannot delete: this coach owns workout plans. Reassign or delete them first.");
            if (await _db.DietPlans.AnyAsync(p => p.CoachId == u.Coach.Id, ct))
                return Result.Failure("Cannot delete: this coach owns diet plans. Reassign or delete them first.");
        }
        if (u.Trainee != null)
        {
            if (await _db.Subscriptions.AnyAsync(s => s.TraineeId == u.Trainee.Id, ct))
                return Result.Failure("Cannot delete: this trainee has subscriptions. Cancel them first.");
            if (await _db.WorkoutPlans.AnyAsync(p => p.TraineeId == u.Trainee.Id, ct))
                return Result.Failure("Cannot delete: this trainee has assigned workout plans.");
            if (await _db.ExerciseLogs.AnyAsync(l => l.TraineeId == u.Trainee.Id, ct))
                return Result.Failure("Cannot delete: this trainee has logged workouts.");
            if (await _db.ProgressLogs.AnyAsync(l => l.TraineeId == u.Trainee.Id, ct))
                return Result.Failure("Cannot delete: this trainee has progress logs.");
            if (await _db.Attendances.AnyAsync(a => a.TraineeId == u.Trainee.Id, ct))
                return Result.Failure("Cannot delete: this trainee has attendance records.");
        }

        // Detach the 1:1 Coach/Trainee rows first.
        if (u.Coach != null) _db.Coaches.Remove(u.Coach);
        if (u.Trainee != null) _db.Trainees.Remove(u.Trainee);

        // Tokens / notifications cascade by FK; nothing to do.

        _db.Users.Remove(u);
        await _db.SaveChangesAsync(ct);
        return Result.Success();
    }

    private async Task<Users?> LoadAsync(long id, CancellationToken ct) =>
        await _db.Users
            .Include(u => u.Gym)
            .Include(u => u.Coach)
            .Include(u => u.Trainee)
            .FirstOrDefaultAsync(u => u.Id == id, ct);

    private bool CanManage(Users u)
    {
        if (_current.Role == UserRole.SuperAdmin) return true;
        if (_current.Role == UserRole.Admin) return _current.GymId == u.GymId;
        return false;
    }

    private static ManagedUserDto MapDto(Users u) => new()
    {
        Id = u.Id,
        GymId = u.GymId,
        GymName = u.Gym?.Name,
        FullName = u.FullName,
        PhoneNumber = u.PhoneNumber,
        Email = u.Email,
        ProfileImageUrl = u.ProfileImageUrl,
        Role = UserRole.ToName(u.Role),
        RoleValue = u.Role,
        IsActive = u.IsActive,
        CreatedAt = u.CreatedAt,
        CoachId = u.Coach?.Id,
        TraineeId = u.Trainee?.Id
    };
}
