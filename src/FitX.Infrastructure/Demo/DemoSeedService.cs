using FitX.Domain.Entities;
using FitX.Domain.Enums;
using FitX.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FitX.Infrastructure.Demo;

/// <summary>
/// Inserts realistic example data into the FitCoatch database.
/// Idempotent — each entity is keyed by a stable column (slug, phone, name)
/// so re-running the seeder doesn't duplicate rows.
/// Intended for development / demo environments only.
/// </summary>
public class DemoSeedService
{
    private readonly FitCoatchDbContext _db;
    public DemoSeedService(FitCoatchDbContext db) => _db = db;

    private const string DemoPassword = "Demo#12345";

    public async Task<SeedReport> SeedAsync(CancellationToken ct = default)
    {
        var r = new SeedReport();

        // ---------- Gyms ----------
        var gym1 = await EnsureGymAsync("oxygen", "Oxygen Gym", "+20 100 000 1111",
            "12 Tahrir St, Downtown, Cairo", "/uploads/gyms/oxygen.png", r, ct);
        var gym2 = await EnsureGymAsync("iron-forge", "Iron Forge", "+20 100 000 2222",
            "45 Corniche, Alexandria", "/uploads/gyms/iron-forge.png", r, ct);

        // ---------- Users ----------
        var superAdminPwd = BCrypt.Net.BCrypt.HashPassword(DemoPassword);
        var admin1 = await EnsureUserAsync(gym1.Id, "Khaled Ahmed", "+201001000002",
            "admin1@gym.com", roleInt: 2, profile: null, superAdminPwd, r, ct);
        var admin2 = await EnsureUserAsync(gym2.Id, "Amira Hassan", "+201001000003",
            "admin2@gym.com", roleInt: 2, profile: null, superAdminPwd, r, ct);
        var superAdmin = await EnsureUserAsync(gym1.Id, "Sara Mostafa", "+201001000001",
            "super@gym.com", roleInt: 1, profile: null, superAdminPwd, r, ct);

        var coach1User = await EnsureUserAsync(gym1.Id, "Omar Said", "+201001000010",
            "coach1@gym.com", roleInt: 3, profile: null, superAdminPwd, r, ct);
        var coach2User = await EnsureUserAsync(gym2.Id, "Mona Adel", "+201001000020",
            "coach2@gym.com", roleInt: 3, profile: null, superAdminPwd, r, ct);

        var trainee1User = await EnsureUserAsync(gym1.Id, "Alex Miller", "+201001000101",
            "alex@gym.com", roleInt: 4, profile: null, superAdminPwd, r, ct);
        var trainee2User = await EnsureUserAsync(gym1.Id, "Sarah Chen", "+201001000102",
            "sarah@gym.com", roleInt: 4, profile: null, superAdminPwd, r, ct);
        var trainee3User = await EnsureUserAsync(gym1.Id, "James Knight", "+201001000103",
            "james@gym.com", roleInt: 4, profile: null, superAdminPwd, r, ct);
        var trainee4User = await EnsureUserAsync(gym2.Id, "Lily Wong", "+201001000201",
            "lily@gym.com", roleInt: 4, profile: null, superAdminPwd, r, ct);
        var trainee5User = await EnsureUserAsync(gym2.Id, "Marcus Vane", "+201001000202",
            "marcus@gym.com", roleInt: 4, profile: null, superAdminPwd, r, ct);

        // ---------- Coaches / Trainees 1:1 ----------
        var coach1 = await EnsureCoachAsync(coach1User.Id, gym1.Id, "10 years strength & conditioning. Powerlifting background.", 10, r, ct);
        var coach2 = await EnsureCoachAsync(coach2User.Id, gym2.Id, "Olympic weightlifting coach, 7 years.", 7, r, ct);

        var t1 = await EnsureTraineeAsync(trainee1User.Id, gym1.Id, 84.5m, 178m, "Bulking", r, ct);
        var t2 = await EnsureTraineeAsync(trainee2User.Id, gym1.Id, 62.0m, 165m, "Fat Loss", r, ct);
        var t3 = await EnsureTraineeAsync(trainee3User.Id, gym1.Id, 92.0m, 185m, "Strength", r, ct);
        var t4 = await EnsureTraineeAsync(trainee4User.Id, gym2.Id, 58.0m, 162m, "Maintain", r, ct);
        var t5 = await EnsureTraineeAsync(trainee5User.Id, gym2.Id, 78.0m, 180m, "Hypertrophy", r, ct);

        // ---------- Exercises (gym-agnostic library) ----------
        // VideoUrl: YouTube *search* URLs are used as safe placeholders — they always resolve.
        // Coaches can replace with a direct https://www.youtube.com/watch?v=... URL via the editor.
        var benchPress     = await EnsureExerciseAsync("Bench Press",       "Compound chest press with a barbell.", "Chest",     "Intermediate", YtSearch("barbell bench press proper form"),       "/uploads/exercises/bench.png",   r, ct);
        var squat          = await EnsureExerciseAsync("Barbell Back Squat", "King of lower-body exercises.",        "Quads",     "Advanced",     YtSearch("barbell back squat tutorial"),           "/uploads/exercises/squat.png",   r, ct);
        var deadlift       = await EnsureExerciseAsync("Deadlift",          "Full-body hip hinge.",                 "Back",      "Pro",          YtSearch("conventional deadlift technique"),       "/uploads/exercises/dead.png",    r, ct);
        var inclineDb      = await EnsureExerciseAsync("Incline Dumbbell Press", "Upper chest focused press.",      "Upper Chest","Intermediate", YtSearch("incline dumbbell press how to"),         "/uploads/exercises/incdb.png",   r, ct);
        var tricepPushdown = await EnsureExerciseAsync("Cable Tricep Pushdown", "Isolation for triceps.",           "Triceps",   "Beginner",     YtSearch("cable tricep pushdown form"),            "/uploads/exercises/tris.png",    r, ct);
        var rdl            = await EnsureExerciseAsync("Romanian Deadlift", "Hamstring-focused hip hinge.",          "Hamstrings","Intermediate", YtSearch("romanian deadlift technique"),           "/uploads/exercises/rdl.png",     r, ct);
        var pullUp         = await EnsureExerciseAsync("Pull-Up",            "Bodyweight back compound.",            "Back",      "Advanced",     YtSearch("pull up proper form"),                   "/uploads/exercises/pullup.png",  r, ct);
        var ohp            = await EnsureExerciseAsync("Overhead Press",     "Standing barbell shoulder press.",     "Shoulders", "Advanced",     YtSearch("overhead press barbell tutorial"),       "/uploads/exercises/ohp.png",     r, ct);
        var legPress       = await EnsureExerciseAsync("Leg Press",          "Machine quad/glute press.",            "Quads",     "Beginner",     YtSearch("leg press machine how to"),              "/uploads/exercises/legpress.png",r, ct);
        var bicepCurl      = await EnsureExerciseAsync("Dumbbell Bicep Curl", "Classic isolation for biceps.",       "Biceps",    "Beginner",     YtSearch("dumbbell bicep curl form"),              "/uploads/exercises/curl.png",    r, ct);

        // ---------- Exercise children (steps / benefits / mistakes) ----------
        await EnsureExerciseChildrenAsync(benchPress,
            steps:    new[] { "Lie flat with eyes under the bar.", "Grip slightly wider than shoulder-width.", "Unrack, lower to mid-chest with control.", "Press up explosively, keep shoulders pinned." },
            benefits: new[] { "Builds upper-body pressing strength.", "Develops chest, anterior delts, and triceps." },
            mistakes: new[] { "Bouncing the bar off the chest.", "Flaring elbows out to 90°." },
            r: r, ct: ct);
        await EnsureExerciseChildrenAsync(squat,
            steps:    new[] { "Set the bar across upper traps.", "Brace, unrack, take two steps back.", "Descend until thighs are parallel.", "Drive the floor away with the mid-foot." },
            benefits: new[] { "Builds total lower-body strength.", "Improves athletic transfer and core bracing." },
            mistakes: new[] { "Knees collapsing inward.", "Cutting depth short under load." },
            r: r, ct: ct);
        await EnsureExerciseChildrenAsync(deadlift,
            steps:    new[] { "Bar over mid-foot, shins close.", "Hinge, grip outside knees.", "Wedge into the bar, brace hard.", "Drive floor away — bar travels straight up." },
            benefits: new[] { "Posterior chain hypertrophy.", "Grip strength and full-body tension." },
            mistakes: new[] { "Rounding the lower back.", "Yanking the bar instead of building tension first." },
            r: r, ct: ct);

        // ---------- Workout Plans ----------
        var plan1 = await EnsurePlanAsync(gym1.Id, coach1.Id, t1.Id, "Hypertrophy Upper A",
            "4-week upper-body hypertrophy block.", new DateOnly(2026, 5, 1), new DateOnly(2026, 5, 28), false, r, ct);
        var plan2 = await EnsurePlanAsync(gym1.Id, coach1.Id, t3.Id, "Strength PPL",
            "Push/Pull/Legs strength template.", new DateOnly(2026, 5, 1), new DateOnly(2026, 6, 30), true, r, ct);
        var plan3 = await EnsurePlanAsync(gym2.Id, coach2.Id, t5.Id, "Full Body 3-Day",
            "Three full-body sessions per week.", new DateOnly(2026, 5, 1), new DateOnly(2026, 5, 31), false, r, ct);

        // ---------- Workout Days ----------
        var p1d1 = await EnsureDayAsync(plan1.Id, "Chest & Triceps", 1, r, ct);
        var p1d2 = await EnsureDayAsync(plan1.Id, "Back & Biceps",   2, r, ct);
        var p1d3 = await EnsureDayAsync(plan1.Id, "Shoulders",        3, r, ct);

        var p2d1 = await EnsureDayAsync(plan2.Id, "Push", 1, r, ct);
        var p2d2 = await EnsureDayAsync(plan2.Id, "Pull", 2, r, ct);
        var p2d3 = await EnsureDayAsync(plan2.Id, "Legs", 3, r, ct);

        var p3d1 = await EnsureDayAsync(plan3.Id, "Full Body A", 1, r, ct);
        var p3d2 = await EnsureDayAsync(plan3.Id, "Full Body B", 2, r, ct);

        // ---------- Workout Exercises (per-day lines) ----------
        await EnsureLineAsync(p1d1.Id, benchPress.Id,    4, 8,  80m, 120, "Focus on form.",    1, r, ct);
        await EnsureLineAsync(p1d1.Id, inclineDb.Id,     4, 10, 30m, 90,  "Pause at the top.", 2, r, ct);
        await EnsureLineAsync(p1d1.Id, tricepPushdown.Id, 3, 15, 25m, 60,  null,                3, r, ct);

        await EnsureLineAsync(p1d2.Id, pullUp.Id,        4, 8,  null, 120, "Strict form.",   1, r, ct);
        await EnsureLineAsync(p1d2.Id, bicepCurl.Id,     3, 12, 12m,  60,  null,             2, r, ct);

        await EnsureLineAsync(p1d3.Id, ohp.Id,           5, 5,  45m,  150, "Linear progression.", 1, r, ct);

        await EnsureLineAsync(p2d1.Id, benchPress.Id,    5, 5,  90m, 180, "Deload week 4.",   1, r, ct);
        await EnsureLineAsync(p2d1.Id, ohp.Id,           4, 6,  50m, 120, null,               2, r, ct);
        await EnsureLineAsync(p2d2.Id, deadlift.Id,      3, 5, 140m, 180, "Reset every rep.", 1, r, ct);
        await EnsureLineAsync(p2d2.Id, pullUp.Id,        4, 8,  null, 90, null,               2, r, ct);
        await EnsureLineAsync(p2d3.Id, squat.Id,         5, 5, 120m, 180, "Below parallel.",  1, r, ct);
        await EnsureLineAsync(p2d3.Id, rdl.Id,           3, 10, 80m,  90, null,               2, r, ct);

        await EnsureLineAsync(p3d1.Id, squat.Id,         3, 8,  80m, 120, null, 1, r, ct);
        await EnsureLineAsync(p3d1.Id, benchPress.Id,    3, 10, 60m, 120, null, 2, r, ct);
        await EnsureLineAsync(p3d1.Id, pullUp.Id,        3, 8,  null, 90, null, 3, r, ct);
        await EnsureLineAsync(p3d2.Id, deadlift.Id,      3, 6, 100m, 180, null, 1, r, ct);
        await EnsureLineAsync(p3d2.Id, ohp.Id,           3, 8,  40m, 120, null, 2, r, ct);
        await EnsureLineAsync(p3d2.Id, legPress.Id,      3, 12, 150m, 90, null, 3, r, ct);

        // ---------- Subscriptions + Payments ----------
        var sub1 = await EnsureSubscriptionAsync(gym1.Id, t1.Id,
            new DateOnly(2026, 5, 1), new DateOnly(2026, 7, 31), 1500m, 1, r, ct);  // active
        var sub2 = await EnsureSubscriptionAsync(gym1.Id, t2.Id,
            new DateOnly(2026, 4, 1), new DateOnly(2026, 4, 30), 500m,  2, r, ct);  // expired
        var sub3 = await EnsureSubscriptionAsync(gym1.Id, t3.Id,
            new DateOnly(2026, 5, 1), new DateOnly(2026, 11, 1), 3000m, 1, r, ct);
        var sub4 = await EnsureSubscriptionAsync(gym2.Id, t4.Id,
            new DateOnly(2026, 5, 5), new DateOnly(2026, 8, 5),  1200m, 1, r, ct);
        var sub5 = await EnsureSubscriptionAsync(gym2.Id, t5.Id,
            new DateOnly(2026, 5, 1), new DateOnly(2026, 5, 31), 500m,  3, r, ct);  // cancelled

        await EnsurePaymentAsync(sub1.Id, 1500m, 1, new DateTime(2026, 5, 1, 10, 30, 0), r, ct);
        await EnsurePaymentAsync(sub3.Id, 3000m, 2, new DateTime(2026, 5, 1, 14, 15, 0), r, ct);
        await EnsurePaymentAsync(sub4.Id, 1200m, 1, new DateTime(2026, 5, 5, 11,  0, 0), r, ct);

        // ---------- Attendance ----------
        await EnsureAttendanceAsync(gym1.Id, t1.Id, new DateTime(2026, 5, 8,  8, 30, 0), new DateTime(2026, 5, 8,  9, 45, 0), r, ct);
        await EnsureAttendanceAsync(gym1.Id, t1.Id, new DateTime(2026, 5, 9,  8, 15, 0), new DateTime(2026, 5, 9,  9, 30, 0), r, ct);
        await EnsureAttendanceAsync(gym1.Id, t3.Id, new DateTime(2026, 5, 8, 18,  0, 0), new DateTime(2026, 5, 8, 19, 30, 0), r, ct);
        await EnsureAttendanceAsync(gym2.Id, t4.Id, new DateTime(2026, 5, 9,  6, 15, 0), new DateTime(2026, 5, 9,  7, 15, 0), r, ct);

        // ---------- Progress Logs ----------
        await EnsureProgressAsync(gym1.Id, t1.Id, 85.5m, 18.0m, 104m, 84m, 38.0m, "Starting point", new DateTime(2026, 4, 15), r, ct);
        await EnsureProgressAsync(gym1.Id, t1.Id, 84.5m, 17.5m, 104m, 82m, 38.5m, "Two weeks in",   new DateTime(2026, 4, 30), r, ct);
        await EnsureProgressAsync(gym1.Id, t2.Id, 64.0m, 26.0m,  88m, 76m, 30.0m, null,             new DateTime(2026, 4, 15), r, ct);
        await EnsureProgressAsync(gym1.Id, t2.Id, 62.0m, 24.0m,  87m, 73m, 29.5m, "Cutting going well", new DateTime(2026, 5, 1), r, ct);

        // ---------- Diet Plans + Meals ----------
        var diet1 = await EnsureDietPlanAsync(gym1.Id, coach1.Id, t2.Id, "Cutting Plan",
            "Target 1800 kcal / 160g P / 180g C / 50g F", r, ct);
        await EnsureMealAsync(diet1.Id, "Breakfast — Oats & Whey",   320, 25m, 45m, 5m,  "1 bowl + 1 scoop", r, ct);
        await EnsureMealAsync(diet1.Id, "Lunch — Chicken & Rice",    620, 55m, 70m, 12m, "400g portion",     r, ct);
        await EnsureMealAsync(diet1.Id, "Dinner — Salmon & Veggies", 540, 45m, 30m, 22m, null,               r, ct);
        await EnsureMealAsync(diet1.Id, "Snack — Greek Yogurt",      180, 18m, 14m, 6m,  null,               r, ct);

        // ---------- Notifications ----------
        await EnsureNotificationAsync(trainee1User.Id, "Workout reminder",
            "Leg day starts at 7pm tonight. Bring lifting shoes.", false, new DateTime(2026, 5, 8, 12, 0, 0), r, ct);
        await EnsureNotificationAsync(trainee2User.Id, "New diet plan assigned",
            "Coach Omar assigned a cutting plan for you. Open the Diet page to review.", false, new DateTime(2026, 5, 7, 18, 30, 0), r, ct);
        await EnsureNotificationAsync(trainee3User.Id, "Membership renewed",
            "Your 6-month subscription is now active. Welcome back!", true, new DateTime(2026, 5, 1, 14, 16, 0), r, ct);
        await EnsureNotificationAsync(admin1.Id, "5 pending users",
            "5 users are awaiting your approval. Open the Users page.", false, new DateTime(2026, 5, 8, 9, 0, 0), r, ct);

        // ---------- ContactUs ----------
        await EnsureContactAsync(gym1.Id, "Oxygen Gym",
            "Mahmoud Yousef", "mahmoud@example.com", "+20 100 555 7878",
            "Trial week?", "Hi, is there a free trial week for new members? Thanks.", false, false,
            new DateTime(2026, 5, 6, 11, 15, 0), r, ct);
        await EnsureContactAsync(gym1.Id, "Oxygen Gym",
            "Lina Tarek", "lina@example.com", null,
            "Pre-natal classes", "Do you offer pre-natal fitness classes?", true, false,
            new DateTime(2026, 5, 4, 16, 22, 0), r, ct);
        await EnsureContactAsync(null, null,
            "Anonymous", null, "+20 100 444 1234",
            null, "Are gym hours different during Ramadan?", true, true,
            new DateTime(2026, 5, 3, 13, 0, 0), r, ct);

        return r;
    }

    // ---------------- Idempotent ensures ----------------

    private async Task<Gym> EnsureGymAsync(string slug, string name, string phone, string address, string logoUrl, SeedReport r, CancellationToken ct)
    {
        var existing = await _db.Gyms.FirstOrDefaultAsync(g => g.Slug == slug, ct);
        if (existing != null) { r.Skipped("Gym", name); return existing; }
        var gym = new Gym
        {
            Slug = slug, Name = name, PhoneNumber = phone, Address = address, LogoUrl = logoUrl,
            IsActive = true, CreatedAt = DateTime.UtcNow,
            StartDate = new DateTime(2026, 1, 1), EndDate = new DateTime(2027, 1, 1)
        };
        _db.Gyms.Add(gym);
        await _db.SaveChangesAsync(ct);
        r.Created("Gym", name);
        return gym;
    }

    private async Task<Users> EnsureUserAsync(long gymId, string fullName, string phone, string email,
        int roleInt, string? profile, string passwordHash, SeedReport r, CancellationToken ct)
    {
        var existing = await _db.Users.FirstOrDefaultAsync(u => u.PhoneNumber == phone, ct);
        if (existing != null)
        {
            // Repair legacy / stub hashes ("HASH123" and friends) that pre-date the BCrypt
            // migration. Anything not starting with "$2" cannot be verified by BCrypt.Verify,
            // so the user can never log in until we replace it. Idempotent — re-running the
            // seed is the canonical fix.
            if (!existing.PasswordHash.StartsWith("$2", StringComparison.Ordinal))
            {
                existing.PasswordHash = passwordHash;   // already a fresh BCrypt hash
                await _db.SaveChangesAsync(ct);
                r.Created("User (hash repaired)", fullName);
                return existing;
            }
            r.Skipped("User", fullName);
            return existing;
        }
        var u = new Users
        {
            GymId = gymId, FullName = fullName, PhoneNumber = phone, Email = email,
            PasswordHash = passwordHash, Role = roleInt, ProfileImageUrl = profile,
            IsActive = true, CreatedAt = DateTime.UtcNow
        };
        _db.Users.Add(u);
        await _db.SaveChangesAsync(ct);
        r.Created("User", fullName);
        return u;
    }

    private async Task<Coach> EnsureCoachAsync(long userId, long gymId, string bio, int years, SeedReport r, CancellationToken ct)
    {
        var existing = await _db.Coaches.FirstOrDefaultAsync(c => c.UserId == userId, ct);
        if (existing != null) { r.Skipped("Coach", $"#{userId}"); return existing; }
        var c = new Coach { UserId = userId, GymId = gymId, Bio = bio, ExperienceYears = years, CreatedAt = DateTime.UtcNow };
        _db.Coaches.Add(c);
        await _db.SaveChangesAsync(ct);
        r.Created("Coach", $"#{userId}");
        return c;
    }

    private async Task<Trainee> EnsureTraineeAsync(long userId, long gymId, decimal weight, decimal height, string goal, SeedReport r, CancellationToken ct)
    {
        var existing = await _db.Trainees.FirstOrDefaultAsync(t => t.UserId == userId, ct);
        if (existing != null) { r.Skipped("Trainee", $"#{userId}"); return existing; }
        var t = new Trainee
        {
            UserId = userId, GymId = gymId, Weight = weight, Height = height, Goal = goal, CreatedAt = DateTime.UtcNow
        };
        _db.Trainees.Add(t);
        await _db.SaveChangesAsync(ct);
        r.Created("Trainee", $"#{userId}");
        return t;
    }

    /// <summary>Build a YouTube search-results URL. Always resolves, even if specific video IDs go stale.</summary>
    private static string YtSearch(string query) =>
        $"https://www.youtube.com/results?search_query={Uri.EscapeDataString(query)}";

    private async Task<Exercise> EnsureExerciseAsync(string name, string desc, string muscle, string difficulty,
        string videoUrl, string imageUrl, SeedReport r, CancellationToken ct)
    {
        var existing = await _db.Exercises.FirstOrDefaultAsync(e => e.Name == name, ct);
        if (existing != null) { r.Skipped("Exercise", name); return existing; }
        var e = new Exercise
        {
            Name = name, Description = desc, TargetMuscle = muscle, DifficultyLevel = difficulty,
            VideoUrl = videoUrl, ImageUrl = imageUrl, CreatedAt = DateTime.UtcNow,
            IsActive = true, IsFeatured = false
        };
        _db.Exercises.Add(e);
        await _db.SaveChangesAsync(ct);
        r.Created("Exercise", name);
        return e;
    }

    private async Task EnsureExerciseChildrenAsync(Exercise exercise, string[]? steps, string[]? benefits, string[]? mistakes,
        SeedReport r, CancellationToken ct)
    {
        // Each child set is seeded only if none already exist for that exercise.
        if (steps is { Length: > 0 } &&
            !await _db.ExerciseSteps.AnyAsync(s => s.ExerciseId == exercise.Id, ct))
        {
            for (var i = 0; i < steps.Length; i++)
                _db.ExerciseSteps.Add(new ExerciseStep
                {
                    ExerciseId = exercise.Id,
                    StepNumber = i + 1,
                    Description = steps[i]
                });
            r.Created("ExerciseSteps", $"{exercise.Name} ×{steps.Length}");
        }
        if (benefits is { Length: > 0 } &&
            !await _db.ExerciseBenefits.AnyAsync(b => b.ExerciseId == exercise.Id, ct))
        {
            foreach (var b in benefits)
                _db.ExerciseBenefits.Add(new ExerciseBenefit { ExerciseId = exercise.Id, Benefit = b });
            r.Created("ExerciseBenefits", $"{exercise.Name} ×{benefits.Length}");
        }
        if (mistakes is { Length: > 0 } &&
            !await _db.ExerciseMistakes.AnyAsync(m => m.ExerciseId == exercise.Id, ct))
        {
            foreach (var m in mistakes)
                _db.ExerciseMistakes.Add(new ExerciseMistake { ExerciseId = exercise.Id, Mistake = m });
            r.Created("ExerciseMistakes", $"{exercise.Name} ×{mistakes.Length}");
        }
        await _db.SaveChangesAsync(ct);
    }

    private async Task<WorkoutPlan> EnsurePlanAsync(long gymId, long coachId, long traineeId, string title,
        string? notes, DateOnly? start, DateOnly? end, bool isTemplate, SeedReport r, CancellationToken ct)
    {
        var existing = await _db.WorkoutPlans.FirstOrDefaultAsync(p => p.GymId == gymId && p.Title == title, ct);
        if (existing != null) { r.Skipped("WorkoutPlan", title); return existing; }
        var p = new WorkoutPlan
        {
            GymId = gymId, CoachId = coachId, TraineeId = traineeId, Title = title,
            Notes = notes, StartDate = start, EndDate = end, IsTemplate = isTemplate, CreatedAt = DateTime.UtcNow
        };
        _db.WorkoutPlans.Add(p);
        await _db.SaveChangesAsync(ct);
        r.Created("WorkoutPlan", title);
        return p;
    }

    private async Task<WorkoutDay> EnsureDayAsync(long planId, string dayName, int sortOrder, SeedReport r, CancellationToken ct)
    {
        var existing = await _db.WorkoutDays.FirstOrDefaultAsync(d => d.WorkoutPlanId == planId && d.DayName == dayName, ct);
        if (existing != null) { r.Skipped("WorkoutDay", $"{planId}/{dayName}"); return existing; }
        var d = new WorkoutDay { WorkoutPlanId = planId, DayName = dayName, SortOrder = sortOrder };
        _db.WorkoutDays.Add(d);
        await _db.SaveChangesAsync(ct);
        r.Created("WorkoutDay", $"{planId}/{dayName}");
        return d;
    }

    private async Task EnsureLineAsync(long dayId, long exerciseId, int sets, int reps, decimal? weight,
        int? rest, string? notes, int sortOrder, SeedReport r, CancellationToken ct)
    {
        var existing = await _db.WorkoutExercises
            .FirstOrDefaultAsync(w => w.WorkoutDayId == dayId && w.ExerciseId == exerciseId && w.SortOrder == sortOrder, ct);
        if (existing != null) { r.Skipped("WorkoutExercise", $"day {dayId} #{sortOrder}"); return; }
        _db.WorkoutExercises.Add(new WorkoutExercise
        {
            WorkoutDayId = dayId, ExerciseId = exerciseId,
            Sets = sets, Reps = reps, Weight = weight, RestSeconds = rest, Notes = notes, SortOrder = sortOrder
        });
        await _db.SaveChangesAsync(ct);
        r.Created("WorkoutExercise", $"day {dayId} #{sortOrder}");
    }

    private async Task<Subscription> EnsureSubscriptionAsync(long gymId, long traineeId, DateOnly start, DateOnly end,
        decimal price, int status, SeedReport r, CancellationToken ct)
    {
        var existing = await _db.Subscriptions.FirstOrDefaultAsync(s =>
            s.TraineeId == traineeId && s.StartDate == start && s.EndDate == end, ct);
        if (existing != null) { r.Skipped("Subscription", $"trainee {traineeId} {start:yyyy-MM-dd}"); return existing; }
        var s = new Subscription
        {
            GymId = gymId, TraineeId = traineeId, StartDate = start, EndDate = end, Price = price, Status = status
        };
        _db.Subscriptions.Add(s);
        await _db.SaveChangesAsync(ct);
        r.Created("Subscription", $"trainee {traineeId} {start:yyyy-MM-dd}");
        return s;
    }

    private async Task EnsurePaymentAsync(long subId, decimal amount, int method, DateTime paidAt, SeedReport r, CancellationToken ct)
    {
        var existing = await _db.Payments.FirstOrDefaultAsync(p => p.SubscriptionId == subId && p.PaidAt == paidAt, ct);
        if (existing != null) { r.Skipped("Payment", $"sub {subId}"); return; }
        _db.Payments.Add(new Payment { SubscriptionId = subId, Amount = amount, PaymentMethod = method, PaidAt = paidAt });
        await _db.SaveChangesAsync(ct);
        r.Created("Payment", $"sub {subId}");
    }

    private async Task EnsureAttendanceAsync(long gymId, long traineeId, DateTime inAt, DateTime? outAt, SeedReport r, CancellationToken ct)
    {
        var existing = await _db.Attendances.FirstOrDefaultAsync(a =>
            a.TraineeId == traineeId && a.CheckInTime == inAt, ct);
        if (existing != null) { r.Skipped("Attendance", $"trainee {traineeId} {inAt:yyyy-MM-dd HH:mm}"); return; }
        _db.Attendances.Add(new Attendance { GymId = gymId, TraineeId = traineeId, CheckInTime = inAt, CheckOutTime = outAt });
        await _db.SaveChangesAsync(ct);
        r.Created("Attendance", $"trainee {traineeId} {inAt:yyyy-MM-dd HH:mm}");
    }

    private async Task EnsureProgressAsync(long gymId, long traineeId, decimal weight, decimal? bodyFat,
        decimal? chest, decimal? waist, decimal? arm, string? notes, DateTime loggedAt, SeedReport r, CancellationToken ct)
    {
        var existing = await _db.ProgressLogs.FirstOrDefaultAsync(p =>
            p.TraineeId == traineeId && p.LoggedAt == loggedAt, ct);
        if (existing != null) { r.Skipped("ProgressLog", $"trainee {traineeId} {loggedAt:yyyy-MM-dd}"); return; }
        _db.ProgressLogs.Add(new ProgressLog
        {
            GymId = gymId, TraineeId = traineeId, Weight = weight, BodyFatPercentage = bodyFat,
            Chest = chest, Waist = waist, Arm = arm, Notes = notes, LoggedAt = loggedAt
        });
        await _db.SaveChangesAsync(ct);
        r.Created("ProgressLog", $"trainee {traineeId} {loggedAt:yyyy-MM-dd}");
    }

    private async Task<DietPlan> EnsureDietPlanAsync(long gymId, long coachId, long traineeId, string title, string? notes, SeedReport r, CancellationToken ct)
    {
        var existing = await _db.DietPlans.FirstOrDefaultAsync(d =>
            d.GymId == gymId && d.TraineeId == traineeId && d.Title == title, ct);
        if (existing != null) { r.Skipped("DietPlan", title); return existing; }
        var d = new DietPlan { GymId = gymId, CoachId = coachId, TraineeId = traineeId, Title = title, Notes = notes, CreatedAt = DateTime.UtcNow };
        _db.DietPlans.Add(d);
        await _db.SaveChangesAsync(ct);
        r.Created("DietPlan", title);
        return d;
    }

    private async Task EnsureMealAsync(long dietPlanId, string mealName, int calories, decimal protein, decimal carbs, decimal fats, string? notes, SeedReport r, CancellationToken ct)
    {
        var existing = await _db.DietMeals.FirstOrDefaultAsync(m => m.DietPlanId == dietPlanId && m.MealName == mealName, ct);
        if (existing != null) { r.Skipped("DietMeal", mealName); return; }
        _db.DietMeals.Add(new DietMeal
        {
            DietPlanId = dietPlanId, MealName = mealName, Calories = calories,
            Protein = protein, Carbs = carbs, Fats = fats, Notes = notes
        });
        await _db.SaveChangesAsync(ct);
        r.Created("DietMeal", mealName);
    }

    private async Task EnsureNotificationAsync(long userId, string title, string body, bool isRead, DateTime createdAt, SeedReport r, CancellationToken ct)
    {
        var existing = await _db.Notifications.FirstOrDefaultAsync(n => n.UserId == userId && n.Title == title && n.CreatedAt == createdAt, ct);
        if (existing != null) { r.Skipped("Notification", title); return; }
        _db.Notifications.Add(new Notification { UserId = userId, Title = title, Body = body, IsRead = isRead, CreatedAt = createdAt });
        await _db.SaveChangesAsync(ct);
        r.Created("Notification", title);
    }

    private async Task EnsureContactAsync(long? gymId, string? gymName, string fullName, string? email, string? phone,
        string? subject, string message, bool isRead, bool isHandled, DateTime createdAt, SeedReport r, CancellationToken ct)
    {
        var existing = await _db.ContactUs.FirstOrDefaultAsync(c => c.FullName == fullName && c.CreatedAt == createdAt, ct);
        if (existing != null) { r.Skipped("ContactUs", fullName); return; }
        _db.ContactUs.Add(new ContactUs
        {
            GymId = gymId, GymName = gymName, FullName = fullName, Email = email, PhoneNumber = phone,
            Subject = subject, Message = message, IsRead = isRead, IsHandled = isHandled, CreatedAt = createdAt
        });
        await _db.SaveChangesAsync(ct);
        r.Created("ContactUs", fullName);
    }
}

public class SeedReport
{
    public Dictionary<string, int> CreatedByType { get; } = new();
    public Dictionary<string, int> SkippedByType { get; } = new();
    public List<string> Log { get; } = new();

    public void Created(string type, string label)
    {
        CreatedByType[type] = CreatedByType.GetValueOrDefault(type) + 1;
        Log.Add($"+ {type}: {label}");
    }

    public void Skipped(string type, string label)
    {
        SkippedByType[type] = SkippedByType.GetValueOrDefault(type) + 1;
        Log.Add($"~ {type}: {label} (already exists)");
    }

    public int TotalCreated => CreatedByType.Values.Sum();
    public int TotalSkipped => SkippedByType.Values.Sum();
}
