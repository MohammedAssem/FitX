using FitX.Application.Common;
using FitX.Application.DTOs.Attendance;
using FitX.Application.Interfaces;
using FitX.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace FitX.Application.Services;

public interface IAttendanceService
{
    Task<List<AttendanceDto>> GetTodayAsync(CancellationToken ct = default);
    Task<Result<AttendanceDto>> CheckInAsync(CheckInRequest request, CancellationToken ct = default);
    Task<Result<AttendanceDto>> CheckOutAsync(CheckOutRequest request, CancellationToken ct = default);
}

public class AttendanceService : IAttendanceService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _user;

    public AttendanceService(IApplicationDbContext db, ICurrentUserService user)
    {
        _db = db;
        _user = user;
    }

    public async Task<List<AttendanceDto>> GetTodayAsync(CancellationToken ct = default)
    {
        var today = DateTime.UtcNow.Date;
        var q = _db.Attendances.AsNoTracking().Where(a => a.CheckInTime >= today);
        if (_user.GymId.HasValue) q = q.Where(a => a.GymId == _user.GymId);

        return await q
            .Include(a => a.Trainee).ThenInclude(t => t.User)
            .OrderByDescending(a => a.CheckInTime)
            .Select(a => new AttendanceDto
            {
                Id = a.Id,
                TraineeId = a.TraineeId,
                TraineeName = a.Trainee.User != null ? a.Trainee.User.FullName : null,
                CheckInTime = a.CheckInTime,
                CheckOutTime = a.CheckOutTime
            })
            .ToListAsync(ct);
    }

    public async Task<Result<AttendanceDto>> CheckInAsync(CheckInRequest request, CancellationToken ct = default)
    {
        if (!_user.GymId.HasValue) return Result<AttendanceDto>.Failure("Gym context required");
        var traineeId = request.TraineeId ?? _user.TraineeId;
        if (!traineeId.HasValue) return Result<AttendanceDto>.Failure("Trainee required");

        var att = new Attendance
        {
            GymId = _user.GymId.Value,
            TraineeId = traineeId.Value,
            CheckInTime = DateTime.UtcNow
        };
        _db.Attendances.Add(att);
        await _db.SaveChangesAsync(ct);

        return Result<AttendanceDto>.Success(new AttendanceDto
        {
            Id = att.Id, TraineeId = att.TraineeId,
            CheckInTime = att.CheckInTime, CheckOutTime = att.CheckOutTime
        });
    }

    public async Task<Result<AttendanceDto>> CheckOutAsync(CheckOutRequest request, CancellationToken ct = default)
    {
        var att = await _db.Attendances.FirstOrDefaultAsync(a => a.Id == request.AttendanceId, ct);
        if (att == null) return Result<AttendanceDto>.Failure("Attendance not found");
        if (_user.GymId.HasValue && att.GymId != _user.GymId)
            return Result<AttendanceDto>.Failure("Access denied");

        att.CheckOutTime = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);

        return Result<AttendanceDto>.Success(new AttendanceDto
        {
            Id = att.Id, TraineeId = att.TraineeId,
            CheckInTime = att.CheckInTime, CheckOutTime = att.CheckOutTime
        });
    }
}
