using System.Text.Json;
using FitX.Application.Common;
using FitX.Application.Interfaces;
using FitX.Domain.Entities;
using FitX.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace FitX.Application.AI;

public class AiService : IAiService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _user;
    private readonly IAiProvider _ai;
    private readonly ILogger<AiService> _log;

    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNameCaseInsensitive = true,
        AllowTrailingCommas = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        NumberHandling = System.Text.Json.Serialization.JsonNumberHandling.AllowReadingFromString
    };

    public AiService(IApplicationDbContext db, ICurrentUserService user, IAiProvider ai, ILogger<AiService> log)
    {
        _db = db; _user = user; _ai = ai; _log = log;
    }

    // ============================================================
    // WORKOUT
    // ============================================================

    public async Task<Result<WorkoutGenerationResult>> GenerateWorkoutAsync(GenerateRequest request, CancellationToken ct = default)
    {
        var (user, assessment, err) = await ResolveContextAsync(request.AssessmentId, ct);
        if (err != null || user == null || assessment == null)
            return Result<WorkoutGenerationResult>.Failure(err ?? "No assessment available");

        AiWorkoutPlan ai;
        try
        {
            var raw = await _ai.CompleteJsonAsync(
                Prompts.WorkoutSystem,
                Prompts.WorkoutUser(user, assessment),
                ct);
            ai = ParseJson<AiWorkoutPlan>(raw) ?? throw new Exception("Empty AI response");
        }
        catch (Exception ex)
        {
            _log.LogError(ex, "AI workout generation failed");
            return Result<WorkoutGenerationResult>.Failure($"AI provider error: {ex.Message}");
        }

        if (ai.Days.Count == 0)
            return Result<WorkoutGenerationResult>.Failure("AI returned no workout days");

        // Persist as a WorkoutPlan (+ days + per-day exercise lines).
        var coachId = await ResolveAnyCoachIdAsync(user.GymId, ct);
        var trainee = await _db.Trainees.AsNoTracking().FirstOrDefaultAsync(t => t.UserId == user.Id, ct);

        var plan = new WorkoutPlan
        {
            GymId = user.GymId,
            CoachId = coachId,
            TraineeId = trainee?.Id ?? 0,
            Title = string.IsNullOrWhiteSpace(ai.Title) ? "AI Workout Plan" : ai.Title,
            Notes = $"AI ({_ai.Name}) — generated {DateTime.UtcNow:yyyy-MM-dd HH:mm} UTC",
            CreatedAt = DateTime.UtcNow,
            IsTemplate = trainee == null    // no Trainee row → save as a template
        };

        var dayIdx = 1;
        foreach (var d in ai.Days.OrderBy(x => x.SortOrder == 0 ? int.MaxValue : x.SortOrder))
        {
            var day = new WorkoutDay
            {
                DayName = string.IsNullOrWhiteSpace(d.DayName) ? $"Day {dayIdx}" : d.DayName,
                SortOrder = d.SortOrder > 0 ? d.SortOrder : dayIdx
            };
            int exIdx = 1;
            foreach (var ex in d.Exercises)
            {
                if (string.IsNullOrWhiteSpace(ex.Name)) continue;
                var exercise = await EnsureExerciseAsync(ex, ct);

                var line = new WorkoutExercise
                {
                    ExerciseId = exercise.Id,
                    Sets = Math.Max(1, ex.Sets),
                    Reps = ParseReps(ex.Reps),
                    Weight = ex.WeightKg,
                    RestSeconds = ex.RestSeconds,
                    Notes = ComposeNotes(ex),
                    SortOrder = exIdx++
                };
                day.WorkoutExercises.Add(line);
            }
            plan.WorkoutDays.Add(day);
            dayIdx++;
        }

        _db.WorkoutPlans.Add(plan);
        await _db.SaveChangesAsync(ct);

        return Result<WorkoutGenerationResult>.Success(new WorkoutGenerationResult
        {
            WorkoutPlanId = plan.Id,
            Title = plan.Title,
            DaysCount = plan.WorkoutDays.Count,
            TotalExercises = plan.WorkoutDays.Sum(d => d.WorkoutExercises.Count),
            Ai = ai
        });
    }

    // ============================================================
    // NUTRITION
    // ============================================================

    public async Task<Result<NutritionGenerationResult>> GenerateNutritionAsync(GenerateNutritionRequest request, CancellationToken ct = default)
    {
        var (user, assessment, err) = await ResolveContextAsync(request.AssessmentId, ct);
        if (err != null || user == null || assessment == null)
            return Result<NutritionGenerationResult>.Failure(err ?? "No assessment available");

        // 1) Deterministic targets (BMR + TDEE + macros + water).
        var weight = assessment.CurrentWeight ?? (user.Weight.HasValue ? (decimal)user.Weight.Value : 70m);
        var height = assessment.Height ?? (user.Height.HasValue ? (decimal)user.Height.Value : 170m);
        var age = assessment.Age ?? user.Age ?? 25;
        var gender = assessment.Gender ?? user.Gender;
        var activity = assessment.ActivityLevel ?? "Medium";
        var goal = BmrCalculator.NormalizeGoal(assessment.FitnessGoal ?? user.Target);

        var bmr = BmrCalculator.CalcBmr(weight, height, age, gender);
        var tdee = BmrCalculator.AdjustForGoal(BmrCalculator.CalcTdee(bmr, activity), goal);
        var (p, c, f) = BmrCalculator.MacroSplit(tdee, weight, goal);
        var water = BmrCalculator.WaterLitersFor(weight);

        var targets = new NutritionTargets
        {
            Bmr = bmr, TdeeCalories = tdee,
            ProteinGrams = p, CarbsGrams = c, FatGrams = f, WaterLiters = water,
            ActivityLevel = activity, ActivityFactor = BmrCalculator.ActivityFactor(activity),
            Goal = goal
        };

        // 2) Ask the AI to assemble meals that hit those targets.
        AiMealPlan ai;
        try
        {
            var raw = await _ai.CompleteJsonAsync(
                Prompts.NutritionSystem,
                Prompts.NutritionUser(user, assessment, targets, request.Budget ?? "Medium", request.FoodType),
                ct);
            ai = ParseJson<AiMealPlan>(raw) ?? throw new Exception("Empty AI response");
        }
        catch (Exception ex)
        {
            _log.LogError(ex, "AI nutrition generation failed");
            return Result<NutritionGenerationResult>.Failure($"AI provider error: {ex.Message}");
        }

        // 3) Persist as MealPlan + Meals + MealItems.
        // Deactivate any previous active plan for this user (one active plan at a time).
        var oldActive = await _db.MealPlans.Where(m => m.UserId == user.Id && m.IsActive).ToListAsync(ct);
        foreach (var old in oldActive) { old.IsActive = false; old.UpdatedAt = DateTime.UtcNow; }

        var plan = new MealPlan
        {
            UserId = user.Id,
            GymId = user.GymId,
            AssessmentId = assessment.Id,
            PlanName = string.IsNullOrWhiteSpace(ai.PlanName) ? $"AI Meal Plan – {goal}" : ai.PlanName,
            Goal = goal,
            DailyCalories = tdee,
            ProteinGrams = p,
            CarbsGrams = c,
            FatGrams = f,
            WaterLiters = ai.WaterLiters ?? water,
            Notes = ai.Notes,
            IsAiGenerated = true,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        int sort = 1;
        foreach (var m in ai.Meals.OrderBy(MealTypeRank))
        {
            if (string.IsNullOrWhiteSpace(m.Name)) continue;
            var meal = new Meal
            {
                MealType = NormalizeMealType(m.MealType),
                MealName = m.Name,
                Description = string.IsNullOrWhiteSpace(m.Description) ? m.DescriptionAr : m.Description,
                Calories = m.Calories,
                Protein = m.Protein,
                Carbs = m.Carbs,
                Fat = m.Fat,
                MealTime = ParseTimeOnly(m.MealTime),
                ImageUrl = m.ImageUrl,
                IsRecommended = true,
                SortOrder = sort++,
                CreatedAt = DateTime.UtcNow
            };
            foreach (var it in m.Items)
            {
                if (string.IsNullOrWhiteSpace(it.FoodName)) continue;
                meal.Items.Add(new MealItem
                {
                    FoodName = it.FoodName,
                    Quantity = it.Quantity > 0 ? it.Quantity : 100m,
                    Unit = string.IsNullOrWhiteSpace(it.Unit) ? "gram" : it.Unit,
                    Calories = it.Calories,
                    Protein = it.Protein,
                    Carbs = it.Carbs,
                    Fat = it.Fat,
                    CreatedAt = DateTime.UtcNow
                });
            }
            plan.Meals.Add(meal);
        }

        _db.MealPlans.Add(plan);
        await _db.SaveChangesAsync(ct);

        return Result<NutritionGenerationResult>.Success(new NutritionGenerationResult
        {
            MealPlanId = plan.Id,
            Targets = targets,
            Ai = ai
        });
    }

    // ---------- shared helpers ----------

    private async Task<(Users? user, Assessment? assess, string? error)> ResolveContextAsync(long? assessmentId, CancellationToken ct)
    {
        if (!_user.UserId.HasValue) return (null, null, "Not signed in");

        Assessment? a = null;
        if (assessmentId.HasValue)
            a = await _db.Assessments.AsNoTracking().FirstOrDefaultAsync(x => x.Id == assessmentId.Value, ct);
        else
            a = await _db.Assessments.AsNoTracking()
                .Where(x => x.UserId == _user.UserId)
                .OrderByDescending(x => x.CreatedAt)
                .FirstOrDefaultAsync(ct);

        if (a == null) return (null, null, "No assessment found");

        // Trainee can only generate from their own assessment.
        if (_user.Role == UserRole.Trainee && a.UserId != _user.UserId)
            return (null, null, "Access denied");

        var u = await _db.Users.AsNoTracking().FirstOrDefaultAsync(x => x.Id == a.UserId, ct);
        if (u == null) return (null, null, "User not found");
        return (u, a, null);
    }

    private async Task<long> ResolveAnyCoachIdAsync(long gymId, CancellationToken ct)
        => await _db.Coaches.Where(c => c.GymId == gymId).Select(c => c.Id).FirstOrDefaultAsync(ct);

    private async Task<Exercise> EnsureExerciseAsync(AiWorkoutExercise ai, CancellationToken ct)
    {
        var existing = await _db.Exercises.FirstOrDefaultAsync(e => e.Name == ai.Name, ct);
        if (existing != null) return existing;

        var e = new Exercise
        {
            Name = ai.Name.Trim(),
            ArabicName = string.IsNullOrWhiteSpace(ai.NameAr) ? null : ai.NameAr.Trim(),
            TargetMuscle = ai.TargetMuscle,
            Equipment = ai.Equipment,
            DifficultyLevel = ai.Difficulty,
            VideoUrl = ai.MediaUrl,
            Description = string.IsNullOrWhiteSpace(ai.DescriptionEn) ? ai.DescriptionAr : ai.DescriptionEn,
            CreatedAt = DateTime.UtcNow,
            IsActive = true,
            IsFeatured = false
        };
        _db.Exercises.Add(e);
        await _db.SaveChangesAsync(ct);
        return e;
    }

    private static T? ParseJson<T>(string raw)
    {
        var trimmed = StripFences(raw).Trim();
        return JsonSerializer.Deserialize<T>(trimmed, JsonOpts);
    }

    /// <summary>Some models occasionally wrap JSON in ```json fences despite instructions.</summary>
    private static string StripFences(string s)
    {
        s = s.Trim();
        if (s.StartsWith("```"))
        {
            var firstNl = s.IndexOf('\n');
            if (firstNl > 0) s = s[(firstNl + 1)..];
            if (s.EndsWith("```")) s = s[..^3];
        }
        return s;
    }

    private static int ParseReps(string? reps)
    {
        if (string.IsNullOrWhiteSpace(reps)) return 10;
        // "8-12" → 10 (average), "30s" → 30, "AMRAP" → 0
        var digits = new string(reps.Where(char.IsDigit).ToArray());
        if (string.IsNullOrEmpty(digits)) return 0;
        if (reps.Contains('-'))
        {
            var parts = reps.Split('-');
            if (parts.Length == 2 &&
                int.TryParse(new string(parts[0].Where(char.IsDigit).ToArray()), out var a) &&
                int.TryParse(new string(parts[1].Where(char.IsDigit).ToArray()), out var b))
                return (a + b) / 2;
        }
        return int.TryParse(digits, out var n) ? n : 10;
    }

    private static string? ComposeNotes(AiWorkoutExercise ex)
    {
        var parts = new List<string>();
        if (!string.IsNullOrWhiteSpace(ex.Reps) && ex.Reps.Any(char.IsLetter)) parts.Add($"Reps: {ex.Reps}");
        if (!string.IsNullOrWhiteSpace(ex.DescriptionEn)) parts.Add(ex.DescriptionEn);
        if (!string.IsNullOrWhiteSpace(ex.DescriptionAr)) parts.Add(ex.DescriptionAr);
        return parts.Count == 0 ? null : string.Join(" • ", parts);
    }

    private static string NormalizeMealType(string raw)
    {
        var s = (raw ?? "").Trim().ToLowerInvariant();
        return s switch
        {
            "breakfast" => "Breakfast",
            "lunch"     => "Lunch",
            "dinner"    => "Dinner",
            "snack" or "snacks" or "post-workout" or "pre-workout" => "Snack",
            _ => string.IsNullOrEmpty(raw) ? "Snack" : char.ToUpper(raw[0]) + raw[1..].ToLowerInvariant()
        };
    }

    private static int MealTypeRank(AiMeal m) => NormalizeMealType(m.MealType) switch
    {
        "Breakfast" => 1, "Lunch" => 2, "Snack" => 3, "Dinner" => 4, _ => 5
    };

    private static TimeOnly? ParseTimeOnly(string? hhmm)
        => TimeOnly.TryParse(hhmm, out var t) ? t : null;
}
