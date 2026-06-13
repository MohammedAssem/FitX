using FitX.Application.Common;
using FitX.Application.DTOs.Diet;
using FitX.Application.Interfaces;
using FitX.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace FitX.Application.Services;

public interface IDietService
{
    Task<List<DietPlanDto>> GetForTraineeAsync(long traineeId, CancellationToken ct = default);
    Task<Result<DietPlanDto>> CreateAsync(CreateDietPlanRequest request, CancellationToken ct = default);
}

public class DietService : IDietService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _user;

    public DietService(IApplicationDbContext db, ICurrentUserService user)
    {
        _db = db;
        _user = user;
    }

    public async Task<List<DietPlanDto>> GetForTraineeAsync(long traineeId, CancellationToken ct = default)
    {
        var q = _db.DietPlans.AsNoTracking().Where(p => p.TraineeId == traineeId);
        if (_user.GymId.HasValue) q = q.Where(p => p.GymId == _user.GymId);

        return await q
            .Include(p => p.DietMeals)
            .Include(p => p.Trainee).ThenInclude(t => t.User)
            .OrderByDescending(p => p.CreatedAt)
            .Select(p => new DietPlanDto
            {
                Id = p.Id,
                CoachId = p.CoachId,
                TraineeId = p.TraineeId,
                TraineeName = p.Trainee.User != null ? p.Trainee.User.FullName : null,
                Title = p.Title,
                Notes = p.Notes,
                CreatedAt = p.CreatedAt,
                Meals = p.DietMeals.Select(m => new DietMealDto
                {
                    Id = m.Id, MealName = m.MealName, Calories = m.Calories,
                    Protein = m.Protein, Carbs = m.Carbs, Fats = m.Fats, Notes = m.Notes
                }).ToList()
            })
            .ToListAsync(ct);
    }

    public async Task<Result<DietPlanDto>> CreateAsync(CreateDietPlanRequest request, CancellationToken ct = default)
    {
        if (!_user.GymId.HasValue || !_user.CoachId.HasValue)
            return Result<DietPlanDto>.Failure("Coach context required");

        var plan = new DietPlan
        {
            GymId = _user.GymId.Value,
            CoachId = _user.CoachId.Value,
            TraineeId = request.TraineeId,
            Title = request.Title,
            Notes = request.Notes,
            CreatedAt = DateTime.UtcNow,
            DietMeals = request.Meals.Select(m => new DietMeal
            {
                MealName = m.MealName, Calories = m.Calories,
                Protein = m.Protein, Carbs = m.Carbs, Fats = m.Fats, Notes = m.Notes
            }).ToList()
        };
        _db.DietPlans.Add(plan);
        await _db.SaveChangesAsync(ct);

        return Result<DietPlanDto>.Success(new DietPlanDto
        {
            Id = plan.Id, CoachId = plan.CoachId, TraineeId = plan.TraineeId,
            Title = plan.Title, Notes = plan.Notes, CreatedAt = plan.CreatedAt,
            Meals = plan.DietMeals.Select(m => new DietMealDto
            {
                Id = m.Id, MealName = m.MealName, Calories = m.Calories,
                Protein = m.Protein, Carbs = m.Carbs, Fats = m.Fats, Notes = m.Notes
            }).ToList()
        });
    }
}
