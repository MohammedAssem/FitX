using FitX.Application.AI;

namespace FitX.Infrastructure.AI;

/// <summary>
/// Deterministic fallback that returns a realistic-looking JSON document
/// without contacting any external API. Lets the app run end-to-end during
/// development before an OpenAI/Gemini key is wired up.
/// Triggers when:
///   - <c>Ai:Provider</c> = "Stub" (default), OR
///   - The selected provider's <c>ApiKey</c> is blank.
/// </summary>
public class StubAiProvider : IAiProvider
{
    public string Name => "Stub";

    public Task<string> CompleteJsonAsync(string systemPrompt, string userPrompt, CancellationToken ct = default)
    {
        // Heuristic: detect which prompt is being asked.
        var json = systemPrompt.Contains("nutritionist", StringComparison.OrdinalIgnoreCase)
            ? NutritionStub
            : WorkoutStub;
        return Task.FromResult(json);
    }

    private const string WorkoutStub = """
    {
      "title": "AI Starter Plan",
      "titleAr": "خطة البداية الذكية",
      "daysPerWeek": 3,
      "days": [
        {
          "dayName": "Day 1 – Full Body A",
          "dayNameAr": "اليوم 1 – جسم كامل أ",
          "sortOrder": 1,
          "exercises": [
            { "name": "Barbell Squat", "nameAr": "السكوات بالبار", "targetMuscle": "Quads",
              "equipment": "Barbell", "sets": 4, "reps": "8-10", "weightKg": null, "restSeconds": 120,
              "difficulty": "Intermediate",
              "mediaUrl": "https://www.youtube.com/results?search_query=barbell+squat+form",
              "descriptionEn": "Brace your core, sit back, keep knees tracking over toes. Drive through the mid-foot.",
              "descriptionAr": "شدّ عضلات البطن، اجلس للخلف، حافظ على الركبتين فوق أصابع القدم، وادفع من منتصف القدم." },
            { "name": "Bench Press", "nameAr": "بنش برس", "targetMuscle": "Chest",
              "equipment": "Barbell", "sets": 4, "reps": "8-10", "weightKg": null, "restSeconds": 120,
              "difficulty": "Intermediate",
              "mediaUrl": "https://www.youtube.com/results?search_query=bench+press+form",
              "descriptionEn": "Retract scapulae, bar to mid-chest, drive feet into the floor.",
              "descriptionAr": "اسحب لوحي الكتف، أنزل البار إلى منتصف الصدر، وادفع القدمين في الأرض." },
            { "name": "Romanian Deadlift", "nameAr": "روماني ديدليفت", "targetMuscle": "Hamstrings",
              "equipment": "Barbell", "sets": 3, "reps": "10-12", "weightKg": null, "restSeconds": 90,
              "difficulty": "Intermediate",
              "mediaUrl": "https://www.youtube.com/results?search_query=romanian+deadlift",
              "descriptionEn": "Slight knee bend, hinge at the hips, bar travels close to the legs.",
              "descriptionAr": "ثني خفيف في الركبتين، استدر من الورك، والبار يلامس الساقين." },
            { "name": "Seated Row", "nameAr": "تجديف جالس", "targetMuscle": "Back",
              "equipment": "Cable", "sets": 3, "reps": "10-12", "weightKg": null, "restSeconds": 75,
              "difficulty": "Beginner",
              "mediaUrl": "https://www.youtube.com/results?search_query=seated+cable+row",
              "descriptionEn": "Chest up, pull handles to lower ribs, squeeze the shoulder blades.",
              "descriptionAr": "ارفع الصدر، اسحب المقابض إلى أسفل الأضلاع واضغط لوحي الكتف." },
            { "name": "Plank", "nameAr": "بلانك", "targetMuscle": "Core",
              "equipment": "Bodyweight", "sets": 3, "reps": "45s", "weightKg": null, "restSeconds": 60,
              "difficulty": "Beginner",
              "mediaUrl": "https://www.youtube.com/results?search_query=plank+form",
              "descriptionEn": "Brace abs and glutes, body in a straight line.",
              "descriptionAr": "شدّ البطن والمؤخرة، اجعل الجسم في خط مستقيم." }
          ]
        },
        {
          "dayName": "Day 2 – Full Body B",
          "dayNameAr": "اليوم 2 – جسم كامل ب",
          "sortOrder": 2,
          "exercises": [
            { "name": "Deadlift", "nameAr": "ديدليفت", "targetMuscle": "Back",
              "equipment": "Barbell", "sets": 4, "reps": "5", "weightKg": null, "restSeconds": 180,
              "difficulty": "Advanced",
              "mediaUrl": "https://www.youtube.com/results?search_query=deadlift+technique",
              "descriptionEn": "Bar over mid-foot, wedge in, drive the floor away.",
              "descriptionAr": "البار فوق منتصف القدم، اضغط الجسم على البار، وادفع الأرض بعيدًا." },
            { "name": "Overhead Press", "nameAr": "ضغط أعلى الرأس", "targetMuscle": "Shoulders",
              "equipment": "Barbell", "sets": 4, "reps": "6-8", "weightKg": null, "restSeconds": 120,
              "difficulty": "Intermediate",
              "mediaUrl": "https://www.youtube.com/results?search_query=overhead+press",
              "descriptionEn": "Press straight up, squeeze glutes, no leg drive.",
              "descriptionAr": "ادفع للأعلى مباشرة، اضغط المؤخرة، بدون مساعدة من الساقين." },
            { "name": "Lunge", "nameAr": "لانجز", "targetMuscle": "Quads",
              "equipment": "Dumbbell", "sets": 3, "reps": "10/side", "weightKg": null, "restSeconds": 75,
              "difficulty": "Intermediate",
              "mediaUrl": "https://www.youtube.com/results?search_query=dumbbell+lunge",
              "descriptionEn": "Step forward, drop the back knee, push back to start.",
              "descriptionAr": "تقدم خطوة، أنزل الركبة الخلفية، ثم ادفع للعودة." },
            { "name": "Pull-Up", "nameAr": "العقلة", "targetMuscle": "Back",
              "equipment": "Bodyweight", "sets": 3, "reps": "AMRAP", "weightKg": null, "restSeconds": 120,
              "difficulty": "Advanced",
              "mediaUrl": "https://www.youtube.com/results?search_query=pull+up+form",
              "descriptionEn": "Pull chin over the bar, lower with control.",
              "descriptionAr": "اسحب الذقن فوق البار، وانزل بتحكم." }
          ]
        },
        {
          "dayName": "Day 3 – Full Body C",
          "dayNameAr": "اليوم 3 – جسم كامل ج",
          "sortOrder": 3,
          "exercises": [
            { "name": "Front Squat", "nameAr": "سكوات أمامي", "targetMuscle": "Quads",
              "equipment": "Barbell", "sets": 4, "reps": "6-8", "weightKg": null, "restSeconds": 120,
              "difficulty": "Advanced",
              "mediaUrl": "https://www.youtube.com/results?search_query=front+squat",
              "descriptionEn": "Elbows up, sit straight down, maintain torso angle.",
              "descriptionAr": "ارفع المرفقين، اجلس مستقيمًا، حافظ على زاوية الجذع." },
            { "name": "Incline Dumbbell Press", "nameAr": "ضغط دامبل مائل", "targetMuscle": "Upper Chest",
              "equipment": "Dumbbell", "sets": 3, "reps": "8-10", "weightKg": null, "restSeconds": 90,
              "difficulty": "Intermediate",
              "mediaUrl": "https://www.youtube.com/results?search_query=incline+dumbbell+press",
              "descriptionEn": "30° bench, press up and slightly together at the top.",
              "descriptionAr": "البنش بزاوية 30°، ادفع لأعلى مع تقريب بسيط في الأعلى." },
            { "name": "Face Pull", "nameAr": "سحب الوجه", "targetMuscle": "Rear Delts",
              "equipment": "Cable", "sets": 3, "reps": "12-15", "weightKg": null, "restSeconds": 60,
              "difficulty": "Beginner",
              "mediaUrl": "https://www.youtube.com/results?search_query=face+pull",
              "descriptionEn": "Pull rope to face, elbows high, squeeze rear delts.",
              "descriptionAr": "اسحب الحبل إلى الوجه، المرفقان لأعلى، واضغط الدلتويد الخلفي." }
          ]
        }
      ]
    }
    """;

    private const string NutritionStub = """
    {
      "planName": "AI Starter Meal Plan",
      "planNameAr": "خطة وجبات البداية الذكية",
      "waterLiters": 3.0,
      "notes": "Adjust portions ±10% based on hunger and recovery.",
      "meals": [
        {
          "mealType": "Breakfast", "name": "Oats + Eggs", "nameAr": "شوفان وبيض",
          "description": "Rolled oats with milk and 3 whole eggs scrambled.",
          "descriptionAr": "شوفان مع الحليب و3 بيضات مخفوقة.",
          "calories": 650, "protein": 38, "carbs": 70, "fat": 22, "mealTime": "08:00",
          "imageUrl": null,
          "items": [
            { "foodName": "Rolled Oats", "quantity": 80, "unit": "gram", "calories": 300, "protein": 11, "carbs": 54, "fat": 5 },
            { "foodName": "Whole Milk", "quantity": 200, "unit": "ml",   "calories": 120, "protein": 7,  "carbs": 10, "fat": 6 },
            { "foodName": "Whole Eggs",  "quantity": 3,   "unit": "piece","calories": 230, "protein": 20, "carbs": 1,  "fat": 16 }
          ]
        },
        {
          "mealType": "Lunch", "name": "Chicken & Rice", "nameAr": "دجاج وأرز",
          "description": "Grilled chicken breast with white rice and steamed vegetables.",
          "descriptionAr": "صدر دجاج مشوي مع أرز أبيض وخضار على البخار.",
          "calories": 800, "protein": 60, "carbs": 100, "fat": 14, "mealTime": "13:00",
          "imageUrl": null,
          "items": [
            { "foodName": "Chicken Breast", "quantity": 200, "unit": "gram", "calories": 330, "protein": 62, "carbs": 0,  "fat": 7 },
            { "foodName": "White Rice (cooked)", "quantity": 250, "unit": "gram", "calories": 320, "protein": 6,  "carbs": 70, "fat": 0 },
            { "foodName": "Mixed Vegetables",   "quantity": 150, "unit": "gram", "calories": 60,  "protein": 3,  "carbs": 10, "fat": 1 }
          ]
        },
        {
          "mealType": "Dinner", "name": "Salmon + Quinoa", "nameAr": "سلمون وكينوا",
          "description": "Pan-seared salmon, quinoa, and a side salad.",
          "descriptionAr": "سلمون مشوي بالمقلاة، كينوا، وسلطة جانبية.",
          "calories": 750, "protein": 52, "carbs": 60, "fat": 28, "mealTime": "19:30",
          "imageUrl": null,
          "items": [
            { "foodName": "Salmon Fillet", "quantity": 180, "unit": "gram", "calories": 360, "protein": 36, "carbs": 0,  "fat": 24 },
            { "foodName": "Cooked Quinoa", "quantity": 180, "unit": "gram", "calories": 220, "protein": 8,  "carbs": 40, "fat": 4 },
            { "foodName": "Green Salad",   "quantity": 1,   "unit": "cup",  "calories": 50,  "protein": 2,  "carbs": 8,  "fat": 1 }
          ]
        },
        {
          "mealType": "Snack", "name": "Greek Yogurt + Berries", "nameAr": "زبادي يوناني وتوت",
          "description": "Full-fat Greek yogurt with mixed berries and honey.",
          "descriptionAr": "زبادي يوناني كامل الدسم مع التوت والعسل.",
          "calories": 350, "protein": 22, "carbs": 38, "fat": 10, "mealTime": "16:30",
          "imageUrl": null,
          "items": [
            { "foodName": "Greek Yogurt",  "quantity": 250, "unit": "gram", "calories": 230, "protein": 20, "carbs": 14, "fat": 10 },
            { "foodName": "Mixed Berries", "quantity": 120, "unit": "gram", "calories": 70,  "protein": 1,  "carbs": 16, "fat": 0 },
            { "foodName": "Honey",         "quantity": 15,  "unit": "gram", "calories": 45,  "protein": 0,  "carbs": 12, "fat": 0 }
          ]
        }
      ]
    }
    """;
}
