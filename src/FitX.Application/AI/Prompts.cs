using System.Text;
using FitX.Domain.Entities;

namespace FitX.Application.AI;

/// <summary>
/// All LLM prompts live here so the wording can be tuned without touching service logic.
/// We use a strict system prompt + a structured user prompt that includes the assessment
/// values. JSON-only output is enforced at the provider level.
/// </summary>
public static class Prompts
{
    // ---------- WORKOUT ----------

    public const string WorkoutSystem = """
        You are a certified strength & conditioning coach.
        Generate a personalised weekly workout plan based on the trainee profile.
        OUTPUT RULES:
          - Respond with a single JSON object only. No markdown fences, no commentary.
          - Schema:
            {
              "title": string (English),
              "titleAr": string (Arabic translation of title),
              "daysPerWeek": int (1-7),
              "days": [
                {
                  "dayName": string (e.g. "Day 1 – Push"),
                  "dayNameAr": string (Arabic),
                  "sortOrder": int (1-based),
                  "exercises": [
                    {
                      "name": string,
                      "nameAr": string,
                      "targetMuscle": string,
                      "equipment": string,
                      "sets": int,
                      "reps": string (e.g. "8-12" or "30s"),
                      "weightKg": number|null,
                      "restSeconds": int,
                      "difficulty": "Beginner|Intermediate|Advanced|Pro|Elite",
                      "mediaUrl": string (a public YouTube/GIF URL demonstrating proper form),
                      "descriptionEn": string (1-3 sentences: cues, tempo, form),
                      "descriptionAr": string (Arabic translation of descriptionEn)
                    }
                  ]
                }
              ]
            }
          - Tailor sets/reps/weights to the trainee's experience, equipment, and injuries.
          - If the trainee reports an injury, exclude movements that aggravate it and add a "note" in descriptionEn/Ar.
          - For mediaUrl, prefer well-known fitness YouTubers; if uncertain, use a YouTube *search* URL of the form
            https://www.youtube.com/results?search_query=<exercise+name>+form.
        """;

    public static string WorkoutUser(Users user, Assessment a) =>
        $$"""
        Trainee profile:
          - Name: {{user.FullName}}
          - Age: {{Or(a.Age, user.Age)}}
          - Gender: {{Or(a.Gender, user.Gender)}}
          - Height (cm): {{Or(a.Height, user.Height)}}
          - Current weight (kg): {{Or(a.CurrentWeight, user.Weight)}}
          - Target weight (kg): {{a.TargetWeight}}
          - Experience level: {{Or(a.ExperienceLevel, user.LevelOfExperience) ?? "Beginner"}}
          - Activity level: {{a.ActivityLevel}}
          - Fitness goal: {{Or(a.FitnessGoal, user.Target) ?? "General fitness"}}
          - Workout days per week: {{a.WorkoutDaysPerWeek}}
          - Workout place: {{a.WorkoutPlace}}
          - Has equipment: {{(a.HasEquipment ? "yes" : "no")}}
          - Equipment details: {{a.EquipmentDetails ?? "none"}}
          - Has injuries: {{(a.HasInjuries ? "yes" : "no")}}
          - Injury details: {{a.InjuryDetails ?? "none"}}
          - Sleep hours/night: {{a.SleepHours}}
          - Notes: {{a.Notes ?? "none"}}

        Build a {{a.WorkoutDaysPerWeek}}-day weekly plan with 5-8 exercises per day.
        """;

    // ---------- NUTRITION ----------

    public const string NutritionSystem = """
        You are a certified sports nutritionist.
        Generate a one-day meal plan that respects the supplied calorie + macro targets.
        OUTPUT RULES:
          - Respond with a single JSON object only. No markdown fences.
          - Schema:
            {
              "planName": string,
              "planNameAr": string,
              "waterLiters": number,
              "notes": string,
              "meals": [
                {
                  "mealType": "Breakfast" | "Lunch" | "Dinner" | "Snack",
                  "name": string,
                  "nameAr": string,
                  "description": string,
                  "descriptionAr": string,
                  "calories": int,
                  "protein": number,
                  "carbs": number,
                  "fat": number,
                  "mealTime": "HH:mm" (24h),
                  "imageUrl": string|null,
                  "items": [
                    { "foodName": string, "quantity": number, "unit": "gram"|"piece"|"cup"|"ml",
                      "calories": int|null, "protein": number|null, "carbs": number|null, "fat": number|null }
                  ]
                }
              ]
            }
          - Provide exactly: 1 Breakfast, 1 Lunch, 1 Dinner, and 1-2 Snacks.
          - The sum of meals' calories must be within ±50 kcal of the daily target supplied.
          - Respect the budget tier (Low/Medium/High) when picking ingredients.
          - Respect the food type / dietary preference exactly.
          - Use realistic ingredient quantities. Prefer commonly available foods.
        """;

    public static string NutritionUser(Users user, Assessment a, NutritionTargets t, string budget, string? foodType)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Targets:");
        sb.AppendLine($"  - Daily calories: {t.TdeeCalories} kcal");
        sb.AppendLine($"  - Protein: {t.ProteinGrams} g");
        sb.AppendLine($"  - Carbs:   {t.CarbsGrams} g");
        sb.AppendLine($"  - Fat:     {t.FatGrams} g");
        sb.AppendLine($"  - Water:   {t.WaterLiters} L");
        sb.AppendLine($"  - Goal:    {t.Goal}");
        sb.AppendLine();
        sb.AppendLine("Trainee:");
        sb.AppendLine($"  - Weight (kg): {Or(a.CurrentWeight, user.Weight)}");
        sb.AppendLine($"  - Gender: {Or(a.Gender, user.Gender)}");
        sb.AppendLine($"  - Activity level: {a.ActivityLevel}");
        sb.AppendLine();
        sb.AppendLine($"Budget tier: {budget}");
        sb.AppendLine($"Food preferences: {foodType ?? "no restrictions"}");
        return sb.ToString();
    }

    private static string? Or(object? a, object? b) => a?.ToString() ?? b?.ToString();
}
