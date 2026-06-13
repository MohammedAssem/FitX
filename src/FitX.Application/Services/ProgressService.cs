using FitX.Application.Common;
using FitX.Application.DTOs.Progress;
using FitX.Application.Interfaces;
using FitX.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace FitX.Application.Services;

public interface IProgressService
{
    Task<List<ProgressLogDto>> GetForTraineeAsync(long traineeId, CancellationToken ct = default);
    Task<Result<ProgressLogDto>> CreateAsync(CreateProgressLogRequest request, CancellationToken ct = default);
}

public class ProgressService : IProgressService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _user;

    public ProgressService(IApplicationDbContext db, ICurrentUserService user)
    {
        _db = db;
        _user = user;
    }

    public async Task<List<ProgressLogDto>> GetForTraineeAsync(long traineeId, CancellationToken ct = default)
    {
        var q = _db.ProgressLogs.AsNoTracking().Where(p => p.TraineeId == traineeId);
        if (_user.GymId.HasValue) q = q.Where(p => p.GymId == _user.GymId);

        return await q
            .OrderByDescending(p => p.LoggedAt)
            .Select(p => new ProgressLogDto
            {
                Id = p.Id,
                TraineeId = p.TraineeId,
                Weight = p.Weight,
                BodyFatPercentage = p.BodyFatPercentage,
                Chest = p.Chest,
                Waist = p.Waist,
                Arm = p.Arm,
                Notes = p.Notes,
                LoggedAt = p.LoggedAt
            })
            .ToListAsync(ct);
    }

    public async Task<Result<ProgressLogDto>> CreateAsync(CreateProgressLogRequest request, CancellationToken ct = default)
    {
        if (!_user.GymId.HasValue) return Result<ProgressLogDto>.Failure("Gym context required");

        var traineeId = request.TraineeId ?? _user.TraineeId;
        if (!traineeId.HasValue) return Result<ProgressLogDto>.Failure("Trainee required");

        var entry = new ProgressLog
        {
            GymId = _user.GymId.Value,
            TraineeId = traineeId.Value,
            Weight = request.Weight,
            BodyFatPercentage = request.BodyFatPercentage,
            Chest = request.Chest,
            Waist = request.Waist,
            Arm = request.Arm,
            Notes = request.Notes,
            LoggedAt = DateTime.UtcNow
        };
        _db.ProgressLogs.Add(entry);
        await _db.SaveChangesAsync(ct);

        return Result<ProgressLogDto>.Success(new ProgressLogDto
        {
            Id = entry.Id,
            TraineeId = entry.TraineeId,
            Weight = entry.Weight,
            BodyFatPercentage = entry.BodyFatPercentage,
            Chest = entry.Chest,
            Waist = entry.Waist,
            Arm = entry.Arm,
            Notes = entry.Notes,
            LoggedAt = entry.LoggedAt
        });
    }
}
