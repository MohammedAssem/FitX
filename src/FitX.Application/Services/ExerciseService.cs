using FitX.Application.Common;
using FitX.Application.DTOs.Exercise;
using FitX.Application.Interfaces;
using FitX.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace FitX.Application.Services;

public interface IExerciseService
{
    Task<PagedResult<ExerciseDto>> GetAllAsync(PageQuery query, CancellationToken ct = default);
    Task<Result<ExerciseDto>> GetByIdAsync(long id, CancellationToken ct = default);
    Task<Result<ExerciseDto>> CreateAsync(CreateExerciseRequest request, CancellationToken ct = default);
    Task<Result<ExerciseDto>> UpdateAsync(long id, UpdateExerciseRequest request, CancellationToken ct = default);
    Task<Result> DeleteAsync(long id, CancellationToken ct = default);
}

public class ExerciseService : IExerciseService
{
    private readonly IApplicationDbContext _db;
    public ExerciseService(IApplicationDbContext db) => _db = db;

    public async Task<PagedResult<ExerciseDto>> GetAllAsync(PageQuery query, CancellationToken ct = default)
    {
        var q = _db.Exercises.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var s = query.Search.Trim();
            q = q.Where(e =>
                e.Name.Contains(s) ||
                (e.ArabicName != null && e.ArabicName.Contains(s)) ||
                (e.Description != null && e.Description.Contains(s)) ||
                (e.TargetMuscle != null && e.TargetMuscle.Contains(s)) ||
                (e.Equipment != null && e.Equipment.Contains(s)) ||
                (e.ExerciseType != null && e.ExerciseType.Contains(s)));
        }

        var total = await q.CountAsync(ct);
        var items = await q
            .OrderBy(e => e.Name)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(e => new ExerciseDto
            {
                Id = e.Id,
                Name = e.Name,
                Description = e.Description,
                TargetMuscle = e.TargetMuscle,
                DifficultyLevel = e.DifficultyLevel,
                VideoUrl = e.VideoUrl,
                ImageUrl = e.ImageUrl,
                CreatedAt = e.CreatedAt,
                ArabicName = e.ArabicName,
                Equipment = e.Equipment,
                SetsCount = e.SetsCount,
                Reps = e.Reps,
                RestTime = e.RestTime,
                CaloriesBurned = e.CaloriesBurned,
                ExerciseType = e.ExerciseType,
                IsFeatured = e.IsFeatured,
                IsActive = e.IsActive
                // Children intentionally omitted on the list endpoint to keep payloads small.
            })
            .ToListAsync(ct);
        return PagedResult<ExerciseDto>.Create(items, query.Page, query.PageSize, total);
    }

    public async Task<Result<ExerciseDto>> GetByIdAsync(long id, CancellationToken ct = default)
    {
        var e = await _db.Exercises.AsNoTracking()
            .Include(x => x.ExerciseSteps)
            .Include(x => x.ExerciseBenefits)
            .Include(x => x.ExerciseMistakes)
            .FirstOrDefaultAsync(x => x.Id == id, ct);
        return e == null ? Result<ExerciseDto>.Failure("Exercise not found") : Result<ExerciseDto>.Success(MapDto(e));
    }

    public async Task<Result<ExerciseDto>> CreateAsync(CreateExerciseRequest request, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            return Result<ExerciseDto>.Failure("Name is required");

        var entity = new Exercise
        {
            Name = request.Name.Trim(),
            Description = Clean(request.Description),
            TargetMuscle = Clean(request.TargetMuscle),
            DifficultyLevel = Clean(request.DifficultyLevel),
            VideoUrl = Clean(request.VideoUrl),
            ImageUrl = Clean(request.ImageUrl),
            CreatedAt = DateTime.UtcNow,
            ArabicName = Clean(request.ArabicName),
            Equipment = Clean(request.Equipment),
            SetsCount = Clean(request.SetsCount),
            Reps = Clean(request.Reps),
            RestTime = Clean(request.RestTime),
            CaloriesBurned = request.CaloriesBurned,
            ExerciseType = Clean(request.ExerciseType),
            IsFeatured = request.IsFeatured ?? false,
            IsActive = request.IsActive ?? true
        };

        AttachChildren(entity, request.Steps, request.Benefits, request.Mistakes);

        _db.Exercises.Add(entity);
        await _db.SaveChangesAsync(ct);
        return Result<ExerciseDto>.Success(MapDto(entity));
    }

    public async Task<Result<ExerciseDto>> UpdateAsync(long id, UpdateExerciseRequest request, CancellationToken ct = default)
    {
        var entity = await _db.Exercises
            .Include(x => x.ExerciseSteps)
            .Include(x => x.ExerciseBenefits)
            .Include(x => x.ExerciseMistakes)
            .FirstOrDefaultAsync(x => x.Id == id, ct);
        if (entity == null) return Result<ExerciseDto>.Failure("Exercise not found");
        if (string.IsNullOrWhiteSpace(request.Name))
            return Result<ExerciseDto>.Failure("Name is required");

        entity.Name = request.Name.Trim();
        entity.Description = Clean(request.Description);
        entity.TargetMuscle = Clean(request.TargetMuscle);
        entity.DifficultyLevel = Clean(request.DifficultyLevel);
        entity.VideoUrl = Clean(request.VideoUrl);
        entity.ImageUrl = Clean(request.ImageUrl);
        entity.ArabicName = Clean(request.ArabicName);
        entity.Equipment = Clean(request.Equipment);
        entity.SetsCount = Clean(request.SetsCount);
        entity.Reps = Clean(request.Reps);
        entity.RestTime = Clean(request.RestTime);
        entity.CaloriesBurned = request.CaloriesBurned;
        entity.ExerciseType = Clean(request.ExerciseType);
        if (request.IsFeatured.HasValue) entity.IsFeatured = request.IsFeatured;
        if (request.IsActive.HasValue) entity.IsActive = request.IsActive;

        // Replace-all semantics: only when the caller supplies a non-null collection.
        if (request.Steps != null)
        {
            _db.ExerciseSteps.RemoveRange(entity.ExerciseSteps);
            entity.ExerciseSteps.Clear();
            int i = 1;
            foreach (var s in request.Steps)
            {
                entity.ExerciseSteps.Add(new ExerciseStep
                {
                    StepNumber = s.StepNumber ?? i,
                    Description = Clean(s.Description)
                });
                i++;
            }
        }

        if (request.Benefits != null)
        {
            _db.ExerciseBenefits.RemoveRange(entity.ExerciseBenefits);
            entity.ExerciseBenefits.Clear();
            foreach (var b in request.Benefits.Where(x => !string.IsNullOrWhiteSpace(x.Benefit)))
                entity.ExerciseBenefits.Add(new ExerciseBenefit { Benefit = b.Benefit!.Trim() });
        }

        if (request.Mistakes != null)
        {
            _db.ExerciseMistakes.RemoveRange(entity.ExerciseMistakes);
            entity.ExerciseMistakes.Clear();
            foreach (var m in request.Mistakes.Where(x => !string.IsNullOrWhiteSpace(x.Mistake)))
                entity.ExerciseMistakes.Add(new ExerciseMistake { Mistake = m.Mistake!.Trim() });
        }

        await _db.SaveChangesAsync(ct);
        return Result<ExerciseDto>.Success(MapDto(entity));
    }

    public async Task<Result> DeleteAsync(long id, CancellationToken ct = default)
    {
        var entity = await _db.Exercises
            .Include(x => x.ExerciseSteps)
            .Include(x => x.ExerciseBenefits)
            .Include(x => x.ExerciseMistakes)
            .FirstOrDefaultAsync(x => x.Id == id, ct);
        if (entity == null) return Result.Failure("Exercise not found");

        // Refuse delete if used in any workout plan or already logged.
        var inUsePlan = await _db.WorkoutExercises.AnyAsync(w => w.ExerciseId == id, ct);
        if (inUsePlan)
            return Result.Failure("Cannot delete: this exercise is referenced by one or more workout plans.");

        // Cascade children manually (FKs are NO_ACTION in the DB).
        _db.ExerciseSteps.RemoveRange(entity.ExerciseSteps);
        _db.ExerciseBenefits.RemoveRange(entity.ExerciseBenefits);
        _db.ExerciseMistakes.RemoveRange(entity.ExerciseMistakes);
        _db.Exercises.Remove(entity);
        await _db.SaveChangesAsync(ct);
        return Result.Success();
    }

    private static string? Clean(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    private static void AttachChildren(Exercise entity,
        IEnumerable<ExerciseStepInput>? steps,
        IEnumerable<ExerciseBenefitInput>? benefits,
        IEnumerable<ExerciseMistakeInput>? mistakes)
    {
        if (steps != null)
        {
            int i = 1;
            foreach (var s in steps)
            {
                entity.ExerciseSteps.Add(new ExerciseStep
                {
                    StepNumber = s.StepNumber ?? i,
                    Description = Clean(s.Description)
                });
                i++;
            }
        }
        if (benefits != null)
            foreach (var b in benefits.Where(x => !string.IsNullOrWhiteSpace(x.Benefit)))
                entity.ExerciseBenefits.Add(new ExerciseBenefit { Benefit = b.Benefit!.Trim() });
        if (mistakes != null)
            foreach (var m in mistakes.Where(x => !string.IsNullOrWhiteSpace(x.Mistake)))
                entity.ExerciseMistakes.Add(new ExerciseMistake { Mistake = m.Mistake!.Trim() });
    }

    private static ExerciseDto MapDto(Exercise e) => new()
    {
        Id = e.Id,
        Name = e.Name,
        Description = e.Description,
        TargetMuscle = e.TargetMuscle,
        DifficultyLevel = e.DifficultyLevel,
        VideoUrl = e.VideoUrl,
        ImageUrl = e.ImageUrl,
        CreatedAt = e.CreatedAt,
        ArabicName = e.ArabicName,
        Equipment = e.Equipment,
        SetsCount = e.SetsCount,
        Reps = e.Reps,
        RestTime = e.RestTime,
        CaloriesBurned = e.CaloriesBurned,
        ExerciseType = e.ExerciseType,
        IsFeatured = e.IsFeatured,
        IsActive = e.IsActive,
        Steps = e.ExerciseSteps
            .OrderBy(s => s.StepNumber ?? int.MaxValue)
            .ThenBy(s => s.Id)
            .Select(s => new ExerciseStepDto { Id = s.Id, StepNumber = s.StepNumber, Description = s.Description })
            .ToList(),
        Benefits = e.ExerciseBenefits
            .OrderBy(b => b.Id)
            .Select(b => new ExerciseBenefitDto { Id = b.Id, Benefit = b.Benefit })
            .ToList(),
        Mistakes = e.ExerciseMistakes
            .OrderBy(m => m.Id)
            .Select(m => new ExerciseMistakeDto { Id = m.Id, Mistake = m.Mistake })
            .ToList(),
    };
}
