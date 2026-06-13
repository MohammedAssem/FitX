namespace FitX.Application.AI;

/// <summary>
/// Mifflin-St Jeor BMR + TDEE + macro split.
/// Deterministic — kept out of the AI prompt so we control the numbers.
/// </summary>
public static class BmrCalculator
{
    /// <summary>
    /// BMR = 10·W + 6.25·H − 5·A + s  where s = +5 (male), −161 (female), 0 (other / unspecified).
    /// </summary>
    public static int CalcBmr(decimal weightKg, decimal heightCm, int age, string? gender)
    {
        var s = NormalizeGender(gender) switch
        {
            "Male" => 5,
            "Female" => -161,
            _ => 0
        };
        var bmr = 10m * weightKg + 6.25m * heightCm - 5m * age + s;
        return (int)Math.Round(bmr);
    }

    /// <summary>Activity multiplier for the Mifflin-St Jeor TDEE step.</summary>
    public static double ActivityFactor(string? activityLevel) =>
        (activityLevel ?? "Medium").Trim().ToLowerInvariant() switch
        {
            "sedentary" or "low"          => 1.20,
            "lightly active" or "light"   => 1.375,
            "moderately active" or "medium" or "moderate" => 1.55,
            "very active" or "high"       => 1.725,
            "extra active" or "athlete"   => 1.90,
            _ => 1.55
        };

    public static int CalcTdee(int bmr, string? activityLevel)
        => (int)Math.Round(bmr * ActivityFactor(activityLevel));

    /// <summary>Adjust TDEE for cut / bulk goals.</summary>
    public static int AdjustForGoal(int tdee, string? goal) =>
        NormalizeGoal(goal) switch
        {
            "Lose Weight" => Math.Max(1200, tdee - 500),
            "Build Muscle" => tdee + 300,
            _ => tdee
        };

    /// <summary>
    /// Reasonable macro defaults given calories + goal. Protein/kg priority:
    ///   Build Muscle → 2.0 g/kg, Lose Weight → 1.8 g/kg, Maintain → 1.6 g/kg.
    /// Fat at 25% of calories, carbs fill the rest.
    /// </summary>
    public static (decimal protein, decimal carbs, decimal fat) MacroSplit(int calories, decimal weightKg, string? goal)
    {
        var proteinPerKg = NormalizeGoal(goal) switch
        {
            "Build Muscle" => 2.0m,
            "Lose Weight" => 1.8m,
            _ => 1.6m
        };
        var protein = Math.Round(weightKg * proteinPerKg, 1);
        var fatKcal = calories * 0.25;
        var fat = Math.Round((decimal)(fatKcal / 9.0), 1);
        var remainingKcal = calories - (double)(protein * 4 + fat * 9);
        var carbs = Math.Round((decimal)Math.Max(0, remainingKcal / 4.0), 1);
        return (protein, carbs, fat);
    }

    public static decimal WaterLitersFor(decimal weightKg)
        => Math.Round(weightKg * 0.033m, 2);  // ~33 ml/kg, classic guidance

    public static string NormalizeGoal(string? g)
    {
        var s = (g ?? "").Trim().ToLowerInvariant();
        if (s.Contains("lose") || s.Contains("cut") || s.Contains("fat loss") || s.Contains("تخس")) return "Lose Weight";
        if (s.Contains("muscle") || s.Contains("bulk") || s.Contains("strength") || s.Contains("بناء")) return "Build Muscle";
        return "Maintain";
    }

    public static string NormalizeGender(string? g)
    {
        var s = (g ?? "").Trim().ToLowerInvariant();
        if (s.StartsWith("m") || s.Contains("ذكر") || s.Contains("رجل")) return "Male";
        if (s.StartsWith("f") || s.Contains("أنث") || s.Contains("امر")) return "Female";
        return "Other";
    }
}
