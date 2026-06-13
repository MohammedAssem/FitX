using System.Net.Http.Json;
using FitX.Client.Models;

namespace FitX.Client.Services;

public class ApiClient
{
    protected readonly HttpClient Http;
    public ApiClient(HttpClient http) => Http = http;
}

public class WorkoutClient : ApiClient
{
    public WorkoutClient(HttpClient http) : base(http) { }

    public async Task<PagedResult<WorkoutPlanModel>?> GetAllAsync(int page = 1, int pageSize = 20, string? search = null, bool? templatesOnly = null)
    {
        var url = $"api/workouts?Page={page}&PageSize={pageSize}";
        if (!string.IsNullOrWhiteSpace(search)) url += $"&Search={Uri.EscapeDataString(search)}";
        if (templatesOnly.HasValue) url += $"&templatesOnly={templatesOnly.Value.ToString().ToLower()}";
        return await Http.GetFromJsonAsync<PagedResult<WorkoutPlanModel>>(url);
    }

    public Task<WorkoutPlanModel?> GetByIdAsync(long id)
        => Http.GetFromJsonAsync<WorkoutPlanModel>($"api/workouts/{id}");

    public async Task<WorkoutPlanModel?> CreateAsync(object request)
    {
        var resp = await Http.PostAsJsonAsync("api/workouts", request);
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<WorkoutPlanModel>();
    }

    // WorkoutDay CRUD
    public async Task<PagedResult<WorkoutDayListItemModel>?> GetDaysAsync(int page = 1, int pageSize = 20, string? search = null, long? planId = null)
    {
        var url = $"api/workouts/days?Page={page}&PageSize={pageSize}";
        if (!string.IsNullOrWhiteSpace(search)) url += $"&Search={Uri.EscapeDataString(search)}";
        if (planId.HasValue) url += $"&WorkoutPlanId={planId.Value}";
        return await Http.GetFromJsonAsync<PagedResult<WorkoutDayListItemModel>>(url);
    }

    public async Task<WorkoutDayListItemModel?> CreateDayAsync(object request)
    {
        var resp = await Http.PostAsJsonAsync("api/workouts/days", request);
        await EnsureOkAsync(resp);
        return await resp.Content.ReadFromJsonAsync<WorkoutDayListItemModel>();
    }

    public async Task<WorkoutDayListItemModel?> UpdateDayAsync(long id, object request)
    {
        var resp = await Http.PutAsJsonAsync($"api/workouts/days/{id}", request);
        await EnsureOkAsync(resp);
        return await resp.Content.ReadFromJsonAsync<WorkoutDayListItemModel>();
    }

    public async Task DeleteDayAsync(long id)
    {
        var resp = await Http.DeleteAsync($"api/workouts/days/{id}");
        await EnsureOkAsync(resp);
    }

    // WorkoutExercise (per-day exercise line) CRUD
    public async Task<PagedResult<WorkoutExerciseListItemModel>?> GetExerciseLinesAsync(
        int page = 1, int pageSize = 20, string? search = null,
        long? dayId = null, long? planId = null, long? exerciseId = null)
    {
        var url = $"api/workouts/exercises?Page={page}&PageSize={pageSize}";
        if (!string.IsNullOrWhiteSpace(search)) url += $"&Search={Uri.EscapeDataString(search)}";
        if (dayId.HasValue) url += $"&WorkoutDayId={dayId.Value}";
        if (planId.HasValue) url += $"&WorkoutPlanId={planId.Value}";
        if (exerciseId.HasValue) url += $"&ExerciseId={exerciseId.Value}";
        return await Http.GetFromJsonAsync<PagedResult<WorkoutExerciseListItemModel>>(url);
    }

    public async Task<WorkoutExerciseListItemModel?> CreateExerciseLineAsync(object request)
    {
        var resp = await Http.PostAsJsonAsync("api/workouts/exercises", request);
        await EnsureOkAsync(resp);
        return await resp.Content.ReadFromJsonAsync<WorkoutExerciseListItemModel>();
    }

    public async Task<WorkoutExerciseListItemModel?> UpdateExerciseLineAsync(long id, object request)
    {
        var resp = await Http.PutAsJsonAsync($"api/workouts/exercises/{id}", request);
        await EnsureOkAsync(resp);
        return await resp.Content.ReadFromJsonAsync<WorkoutExerciseListItemModel>();
    }

    public async Task DeleteExerciseLineAsync(long id)
    {
        var resp = await Http.DeleteAsync($"api/workouts/exercises/{id}");
        await EnsureOkAsync(resp);
    }

    public Task<WorkoutExerciseListItemModel?> GetExerciseLineAsync(long id)
        => Http.GetFromJsonAsync<WorkoutExerciseListItemModel>($"api/workouts/exercises/{id}");

    // Trainee per-set workflow
    public Task<TraineeDayModel?> GetTraineeDayAsync(long workoutDayId)
        => Http.GetFromJsonAsync<TraineeDayModel>($"api/workouts/trainee/day/{workoutDayId}");

    public async Task<SetLogResultModel?> LogSetAsync(long workoutExerciseId, int setNumber, decimal? actualWeight, int? actualReps, bool completed)
    {
        var resp = await Http.PostAsJsonAsync("api/workouts/trainee/log-set",
            new { WorkoutExerciseId = workoutExerciseId, SetNumber = setNumber, ActualWeight = actualWeight, ActualReps = actualReps, Completed = completed });
        await EnsureOkAsync(resp);
        return await resp.Content.ReadFromJsonAsync<SetLogResultModel>();
    }

    /// <summary>Trainee workout history — one row per calendar day, newest first.</summary>
    public Task<List<WorkoutSessionHistoryModel>?> GetMyHistoryAsync(int days = 30)
        => Http.GetFromJsonAsync<List<WorkoutSessionHistoryModel>>($"api/workouts/trainee/history?days={days}");

    private static async Task EnsureOkAsync(HttpResponseMessage resp)
    {
        if (resp.IsSuccessStatusCode) return;
        var raw = await resp.Content.ReadAsStringAsync();
        string message = $"HTTP {(int)resp.StatusCode}";
        try
        {
            using var doc = System.Text.Json.JsonDocument.Parse(raw);
            if (doc.RootElement.TryGetProperty("error", out var e) && e.ValueKind == System.Text.Json.JsonValueKind.String)
                message = e.GetString() ?? message;
        }
        catch { if (!string.IsNullOrWhiteSpace(raw)) message = raw; }
        throw new HttpRequestException(message);
    }
}

public class ExerciseClient : ApiClient
{
    public ExerciseClient(HttpClient http) : base(http) { }

    public async Task<PagedResult<ExerciseModel>?> GetAllAsync(int page = 1, int pageSize = 50, string? search = null)
    {
        var url = $"api/exercises?Page={page}&PageSize={pageSize}";
        if (!string.IsNullOrWhiteSpace(search)) url += $"&Search={Uri.EscapeDataString(search)}";
        return await Http.GetFromJsonAsync<PagedResult<ExerciseModel>>(url);
    }

    public Task<ExerciseModel?> GetByIdAsync(long id)
        => Http.GetFromJsonAsync<ExerciseModel>($"api/exercises/{id}");

    public async Task<ExerciseModel?> CreateAsync(object request)
    {
        var resp = await Http.PostAsJsonAsync("api/exercises", request);
        await EnsureOkAsync(resp);
        return await resp.Content.ReadFromJsonAsync<ExerciseModel>();
    }

    public async Task<ExerciseModel?> UpdateAsync(long id, object request)
    {
        var resp = await Http.PutAsJsonAsync($"api/exercises/{id}", request);
        await EnsureOkAsync(resp);
        return await resp.Content.ReadFromJsonAsync<ExerciseModel>();
    }

    public async Task DeleteAsync(long id)
    {
        var resp = await Http.DeleteAsync($"api/exercises/{id}");
        await EnsureOkAsync(resp);
    }

    private static async Task EnsureOkAsync(HttpResponseMessage resp)
    {
        if (resp.IsSuccessStatusCode) return;
        var raw = await resp.Content.ReadAsStringAsync();
        string message = $"HTTP {(int)resp.StatusCode}";
        try
        {
            using var doc = System.Text.Json.JsonDocument.Parse(raw);
            if (doc.RootElement.TryGetProperty("error", out var e) && e.ValueKind == System.Text.Json.JsonValueKind.String)
                message = e.GetString() ?? message;
        }
        catch { if (!string.IsNullOrWhiteSpace(raw)) message = raw; }
        throw new HttpRequestException(message);
    }
}

public class ProgressClient : ApiClient
{
    public ProgressClient(HttpClient http) : base(http) { }

    public Task<List<ProgressLogModel>?> GetForTraineeAsync(long traineeId)
        => Http.GetFromJsonAsync<List<ProgressLogModel>>($"api/progress/{traineeId}");

    public async Task<ProgressLogModel?> CreateAsync(object request)
    {
        var resp = await Http.PostAsJsonAsync("api/progress", request);
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<ProgressLogModel>();
    }
}

public class SubscriptionsClient : ApiClient
{
    public SubscriptionsClient(HttpClient http) : base(http) { }

    public async Task<PagedResult<SubscriptionModel>?> GetAllAsync(
        int page = 1, int pageSize = 20, string? search = null, int? status = null, long? traineeId = null)
    {
        var url = $"api/subscriptions?Page={page}&PageSize={pageSize}";
        if (!string.IsNullOrWhiteSpace(search)) url += $"&Search={Uri.EscapeDataString(search)}";
        if (status.HasValue) url += $"&Status={status.Value}";
        if (traineeId.HasValue) url += $"&TraineeId={traineeId.Value}";
        return await Http.GetFromJsonAsync<PagedResult<SubscriptionModel>>(url);
    }

    public Task<SubscriptionModel?> GetByIdAsync(long id)
        => Http.GetFromJsonAsync<SubscriptionModel>($"api/subscriptions/{id}");

    public async Task<SubscriptionModel?> CreateAsync(object request)
    {
        var resp = await Http.PostAsJsonAsync("api/subscriptions", request);
        await EnsureOkAsync(resp);
        return await resp.Content.ReadFromJsonAsync<SubscriptionModel>();
    }

    public async Task<SubscriptionModel?> UpdateAsync(long id, object request)
    {
        var resp = await Http.PutAsJsonAsync($"api/subscriptions/{id}", request);
        await EnsureOkAsync(resp);
        return await resp.Content.ReadFromJsonAsync<SubscriptionModel>();
    }

    public async Task DeleteAsync(long id)
    {
        var resp = await Http.DeleteAsync($"api/subscriptions/{id}");
        await EnsureOkAsync(resp);
    }

    private static async Task EnsureOkAsync(HttpResponseMessage resp)
    {
        if (resp.IsSuccessStatusCode) return;
        var raw = await resp.Content.ReadAsStringAsync();
        string message = $"HTTP {(int)resp.StatusCode}";
        try
        {
            using var doc = System.Text.Json.JsonDocument.Parse(raw);
            if (doc.RootElement.TryGetProperty("error", out var e) && e.ValueKind == System.Text.Json.JsonValueKind.String)
                message = e.GetString() ?? message;
        }
        catch { if (!string.IsNullOrWhiteSpace(raw)) message = raw; }
        throw new HttpRequestException(message);
    }
}

public class UploadClient : ApiClient
{
    public UploadClient(HttpClient http) : base(http) { }

    public async Task<string?> UploadImageAsync(Stream content, string fileName, string folder = "general", long maxBytes = 5 * 1024 * 1024)
    {
        using var form = new MultipartFormDataContent();
        var streamContent = new StreamContent(content);
        streamContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(GuessMime(fileName));
        form.Add(streamContent, "file", fileName);

        var resp = await Http.PostAsync($"api/upload/image?folder={Uri.EscapeDataString(folder)}", form);
        resp.EnsureSuccessStatusCode();
        var body = await resp.Content.ReadFromJsonAsync<UploadResponse>();
        return body?.Url;
    }

    private static string GuessMime(string fileName)
    {
        var ext = System.IO.Path.GetExtension(fileName).ToLowerInvariant();
        return ext switch
        {
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            ".webp" => "image/webp",
            ".gif" => "image/gif",
            ".svg" => "image/svg+xml",
            _ => "application/octet-stream"
        };
    }

    private class UploadResponse { public string? Url { get; set; } public string? FileName { get; set; } public long Size { get; set; } }
}

public class NotificationsClient : ApiClient
{
    public NotificationsClient(HttpClient http) : base(http) { }

    public Task<NotificationListResponseModel?> GetMineAsync(int take = 50)
        => Http.GetFromJsonAsync<NotificationListResponseModel>($"api/notifications?take={take}");

    public async Task<int> GetUnreadCountAsync()
    {
        try
        {
            var resp = await Http.GetFromJsonAsync<UnreadCountResponse>("api/notifications/unread-count");
            return resp?.Count ?? 0;
        }
        catch { return 0; }
    }

    public async Task<NotificationModel?> SetReadAsync(long id, bool value)
    {
        var resp = await Http.PutAsJsonAsync($"api/notifications/{id}/read", new { Value = value });
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<NotificationModel>();
    }

    public async Task MarkAllReadAsync()
    {
        var resp = await Http.PostAsync("api/notifications/mark-all-read", null);
        resp.EnsureSuccessStatusCode();
    }

    private class UnreadCountResponse { public int Count { get; set; } }
}

public class ContactClient : ApiClient
{
    public ContactClient(HttpClient http) : base(http) { }

    public async Task<ContactUs?> CreateAsync(object request)
    {
        var resp = await Http.PostAsJsonAsync("api/contact", request);
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<ContactUs>();
    }

    public async Task<PagedResult<ContactUs>?> GetAllAsync(
        int page = 1, int pageSize = 20, string? search = null,
        string? email = null, bool? isRead = null, bool? isHandled = null, long? gymId = null)
    {
        var url = $"api/contact?Page={page}&PageSize={pageSize}";
        if (!string.IsNullOrWhiteSpace(search)) url += $"&Search={Uri.EscapeDataString(search)}";
        if (!string.IsNullOrWhiteSpace(email)) url += $"&Email={Uri.EscapeDataString(email)}";
        if (isRead.HasValue) url += $"&IsRead={(isRead.Value ? "true" : "false")}";
        if (isHandled.HasValue) url += $"&IsHandled={(isHandled.Value ? "true" : "false")}";
        if (gymId.HasValue) url += $"&GymId={gymId.Value}";
        return await Http.GetFromJsonAsync<PagedResult<ContactUs>>(url);
    }

    public async Task<ContactUs?> SetReadAsync(long id, bool value)
    {
        var resp = await Http.PutAsJsonAsync($"api/contact/{id}/read", new { Value = value });
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<ContactUs>();
    }

    public async Task<ContactUs?> SetHandledAsync(long id, bool value)
    {
        var resp = await Http.PutAsJsonAsync($"api/contact/{id}/handled", new { Value = value });
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<ContactUs>();
    }

    public async Task DeleteAsync(long id)
    {
        var resp = await Http.DeleteAsync($"api/contact/{id}");
        if (!resp.IsSuccessStatusCode)
        {
            var raw = await resp.Content.ReadAsStringAsync();
            string message = $"HTTP {(int)resp.StatusCode}";
            try
            {
                using var doc = System.Text.Json.JsonDocument.Parse(raw);
                if (doc.RootElement.TryGetProperty("error", out var e) && e.ValueKind == System.Text.Json.JsonValueKind.String)
                    message = e.GetString() ?? message;
            }
            catch { if (!string.IsNullOrWhiteSpace(raw)) message = raw; }
            throw new HttpRequestException(message);
        }
    }
}

public class UsersClient : ApiClient
{
    public UsersClient(HttpClient http) : base(http) { }

    public async Task<PagedResult<ManagedUserModel>?> GetAllAsync(
        int page = 1, int pageSize = 20, string? search = null,
        string? role = null, bool? isActive = null, long? gymId = null)
    {
        var url = $"api/users?Page={page}&PageSize={pageSize}";
        if (!string.IsNullOrWhiteSpace(search)) url += $"&Search={Uri.EscapeDataString(search)}";
        if (!string.IsNullOrWhiteSpace(role)) url += $"&Role={role}";
        if (isActive.HasValue) url += $"&IsActive={(isActive.Value ? "true" : "false")}";
        if (gymId.HasValue) url += $"&GymId={gymId.Value}";
        return await Http.GetFromJsonAsync<PagedResult<ManagedUserModel>>(url);
    }

    public async Task<ManagedUserModel?> SetActiveAsync(long id, bool isActive)
    {
        var resp = await Http.PutAsJsonAsync($"api/users/{id}/active", new { IsActive = isActive });
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<ManagedUserModel>();
    }

    public async Task<ManagedUserModel?> ChangeRoleAsync(long id, string role)
    {
        var resp = await Http.PutAsJsonAsync($"api/users/{id}/role", new { Role = role });
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<ManagedUserModel>();
    }

    public async Task<ManagedUserModel?> UpdatePhotoAsync(long id, string? url)
    {
        var resp = await Http.PutAsJsonAsync($"api/users/{id}/photo", new { Url = url });
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<ManagedUserModel>();
    }

    public async Task<ManagedUserModel?> UpdateAsync(long id, object request)
    {
        var resp = await Http.PutAsJsonAsync($"api/users/{id}", request);
        await EnsureOkAsync(resp);
        return await resp.Content.ReadFromJsonAsync<ManagedUserModel>();
    }

    public async Task DeleteAsync(long id)
    {
        var resp = await Http.DeleteAsync($"api/users/{id}");
        await EnsureOkAsync(resp);
    }

    private static async Task EnsureOkAsync(HttpResponseMessage resp)
    {
        if (resp.IsSuccessStatusCode) return;
        var raw = await resp.Content.ReadAsStringAsync();
        string message = $"HTTP {(int)resp.StatusCode}";
        try
        {
            using var doc = System.Text.Json.JsonDocument.Parse(raw);
            if (doc.RootElement.TryGetProperty("error", out var e) && e.ValueKind == System.Text.Json.JsonValueKind.String)
                message = e.GetString() ?? message;
        }
        catch { if (!string.IsNullOrWhiteSpace(raw)) message = raw; }
        throw new HttpRequestException(message);
    }
}

public class MealPlanClient : ApiClient
{
    public MealPlanClient(HttpClient http) : base(http) { }

    public async Task<PagedResult<MealPlanListItemModel>?> GetAllAsync(
        int page = 1, int pageSize = 20, string? search = null,
        long? userId = null, bool? isActive = null, string? goal = null)
    {
        var url = $"api/meal-plans?Page={page}&PageSize={pageSize}";
        if (!string.IsNullOrWhiteSpace(search)) url += $"&Search={Uri.EscapeDataString(search)}";
        if (userId.HasValue) url += $"&UserId={userId.Value}";
        if (isActive.HasValue) url += $"&IsActive={(isActive.Value ? "true" : "false")}";
        if (!string.IsNullOrWhiteSpace(goal)) url += $"&Goal={Uri.EscapeDataString(goal)}";
        return await Http.GetFromJsonAsync<PagedResult<MealPlanListItemModel>>(url);
    }

    public Task<MealPlanModel?> GetByIdAsync(long id)
        => Http.GetFromJsonAsync<MealPlanModel>($"api/meal-plans/{id}");

    public Task<MealPlanModel?> GetMyActiveAsync()
        => Http.GetFromJsonAsync<MealPlanModel?>("api/meal-plans/mine/active");

    public async Task SetActiveAsync(long id)
    {
        var resp = await Http.PostAsync($"api/meal-plans/{id}/activate", null);
        await ApiErrors.EnsureOkAsync(resp);
    }

    public async Task DeleteAsync(long id)
    {
        var resp = await Http.DeleteAsync($"api/meal-plans/{id}");
        await ApiErrors.EnsureOkAsync(resp);
    }

    // --- Tracking ---
    public Task<DailyTrackingModel?> GetTodayTrackingAsync()
        => Http.GetFromJsonAsync<DailyTrackingModel?>("api/meal-plans/tracking/today");

    public Task<List<DailyTrackingModel>?> GetTrackingHistoryAsync(int days = 14)
        => Http.GetFromJsonAsync<List<DailyTrackingModel>>($"api/meal-plans/tracking/history?days={days}");

    public async Task<DailyTrackingModel?> UpsertTrackingAsync(object request)
    {
        var resp = await Http.PostAsJsonAsync("api/meal-plans/tracking", request);
        await ApiErrors.EnsureOkAsync(resp);
        return await resp.Content.ReadFromJsonAsync<DailyTrackingModel>();
    }
}

public class AiClient : ApiClient
{
    public AiClient(HttpClient http) : base(http) { }

    public async Task<WorkoutGenerationResultModel?> GenerateWorkoutAsync(long? assessmentId = null)
    {
        var resp = await Http.PostAsJsonAsync("api/ai/generate-workout", new { AssessmentId = assessmentId });
        await ApiErrors.EnsureOkAsync(resp);
        return await resp.Content.ReadFromJsonAsync<WorkoutGenerationResultModel>();
    }

    public async Task<NutritionGenerationResultModel?> GenerateNutritionAsync(string? budget, string? foodType, long? assessmentId = null)
    {
        var resp = await Http.PostAsJsonAsync("api/ai/generate-nutrition",
            new { AssessmentId = assessmentId, Budget = budget, FoodType = foodType });
        await ApiErrors.EnsureOkAsync(resp);
        return await resp.Content.ReadFromJsonAsync<NutritionGenerationResultModel>();
    }
}

public class AssessmentClient : ApiClient
{
    public AssessmentClient(HttpClient http) : base(http) { }

    // Reuse the shared parser that understands both `{error}` and ValidationProblemDetails.
    private static Task EnsureOkAsync(HttpResponseMessage r) => ApiErrors.EnsureOkAsync(r);

    public async Task<PagedResult<AssessmentModel>?> GetAllAsync(
        int page = 1, int pageSize = 20, string? search = null, long? userId = null,
        string? fitnessGoal = null, string? experienceLevel = null)
    {
        var url = $"api/assessments?Page={page}&PageSize={pageSize}";
        if (!string.IsNullOrWhiteSpace(search)) url += $"&Search={Uri.EscapeDataString(search)}";
        if (userId.HasValue) url += $"&UserId={userId.Value}";
        if (!string.IsNullOrWhiteSpace(fitnessGoal)) url += $"&FitnessGoal={Uri.EscapeDataString(fitnessGoal)}";
        if (!string.IsNullOrWhiteSpace(experienceLevel)) url += $"&ExperienceLevel={Uri.EscapeDataString(experienceLevel)}";
        return await Http.GetFromJsonAsync<PagedResult<AssessmentModel>>(url);
    }

    public Task<AssessmentModel?> GetByIdAsync(long id)
        => Http.GetFromJsonAsync<AssessmentModel>($"api/assessments/{id}");

    public Task<AssessmentModel?> GetMineAsync()
        => Http.GetFromJsonAsync<AssessmentModel?>("api/assessments/mine");

    public Task<AssessmentPrefillModel?> GetPrefillAsync(long? userId = null)
    {
        var url = "api/assessments/prefill" + (userId.HasValue ? $"?userId={userId.Value}" : "");
        return Http.GetFromJsonAsync<AssessmentPrefillModel>(url);
    }

    public async Task<AssessmentModel?> CreateAsync(object request)
    {
        var resp = await Http.PostAsJsonAsync("api/assessments", request);
        await EnsureOkAsync(resp);
        return await resp.Content.ReadFromJsonAsync<AssessmentModel>();
    }

    public async Task<AssessmentModel?> UpdateAsync(long id, object request)
    {
        var resp = await Http.PutAsJsonAsync($"api/assessments/{id}", request);
        await EnsureOkAsync(resp);
        return await resp.Content.ReadFromJsonAsync<AssessmentModel>();
    }

    public async Task DeleteAsync(long id)
    {
        var resp = await Http.DeleteAsync($"api/assessments/{id}");
        await EnsureOkAsync(resp);
    }
}

public class GymClient : ApiClient
{
    public GymClient(HttpClient http) : base(http) { }

    public Task<PagedResult<GymModel>?> GetAllAsync(int page = 1, int pageSize = 20)
        => Http.GetFromJsonAsync<PagedResult<GymModel>>($"api/gyms?Page={page}&PageSize={pageSize}");

    public Task<List<GymLookupModel>?> LookupAsync(string? q = null)
    {
        var url = "api/gyms/lookup";
        if (!string.IsNullOrWhiteSpace(q)) url += $"?q={Uri.EscapeDataString(q)}";
        return Http.GetFromJsonAsync<List<GymLookupModel>>(url);
    }

    public async Task<GymModel?> CreateAsync(object request)
    {
        var resp = await Http.PostAsJsonAsync("api/gyms", request);
        await EnsureOkAsync(resp);
        return await resp.Content.ReadFromJsonAsync<GymModel>();
    }

    public async Task<GymModel?> UpdateAsync(long id, object request)
    {
        var resp = await Http.PutAsJsonAsync($"api/gyms/{id}", request);
        await EnsureOkAsync(resp);
        return await resp.Content.ReadFromJsonAsync<GymModel>();
    }

    public async Task DeleteAsync(long id)
    {
        var resp = await Http.DeleteAsync($"api/gyms/{id}");
        await EnsureOkAsync(resp);
    }

    private static async Task EnsureOkAsync(HttpResponseMessage resp)
    {
        if (resp.IsSuccessStatusCode) return;
        var raw = await resp.Content.ReadAsStringAsync();
        string message = $"HTTP {(int)resp.StatusCode}";
        try
        {
            using var doc = System.Text.Json.JsonDocument.Parse(raw);
            if (doc.RootElement.TryGetProperty("error", out var e) && e.ValueKind == System.Text.Json.JsonValueKind.String)
                message = e.GetString() ?? message;
        }
        catch { if (!string.IsNullOrWhiteSpace(raw)) message = raw; }
        throw new HttpRequestException(message);
    }
}

/// <summary>
/// Calls the SuperAdmin smart-reports API. Every request is gated server-side
/// on the SuperAdmin role; on the client we just pass the filter values through.
/// </summary>
public class ReportsClient : ApiClient
{
    public ReportsClient(HttpClient http) : base(http) { }

    public Task<ReportsBundleModel?> GetBundleAsync(DateTime? from = null, DateTime? to = null, long? gymId = null)
        => Http.GetFromJsonAsync<ReportsBundleModel>(BuildUrl("api/reports/bundle", from, to, gymId));

    public Task<KpiOverviewModel?> GetKpisAsync(DateTime? from = null, DateTime? to = null, long? gymId = null)
        => Http.GetFromJsonAsync<KpiOverviewModel>(BuildUrl("api/reports/kpis", from, to, gymId));

    public Task<HealthMonitorsModel?> GetHealthAsync(DateTime? from = null, DateTime? to = null, long? gymId = null)
        => Http.GetFromJsonAsync<HealthMonitorsModel>(BuildUrl("api/reports/health", from, to, gymId));

    public Task<TrendsModel?> GetTrendsAsync(DateTime? from = null, DateTime? to = null, long? gymId = null)
        => Http.GetFromJsonAsync<TrendsModel>(BuildUrl("api/reports/trends", from, to, gymId));

    public Task<LeaderboardsModel?> GetLeaderboardsAsync(DateTime? from = null, DateTime? to = null, long? gymId = null)
        => Http.GetFromJsonAsync<LeaderboardsModel>(BuildUrl("api/reports/leaderboards", from, to, gymId));

    public Task<SegmentationModel?> GetSegmentationAsync(DateTime? from = null, DateTime? to = null, long? gymId = null)
        => Http.GetFromJsonAsync<SegmentationModel>(BuildUrl("api/reports/segmentation", from, to, gymId));

    public Task<EngagementHeatmapModel?> GetHeatmapAsync(DateTime? from = null, DateTime? to = null, long? gymId = null)
        => Http.GetFromJsonAsync<EngagementHeatmapModel>(BuildUrl("api/reports/heatmap", from, to, gymId));

    public Task<SecurityAiModel?> GetSecurityAiAsync(DateTime? from = null, DateTime? to = null, long? gymId = null)
        => Http.GetFromJsonAsync<SecurityAiModel>(BuildUrl("api/reports/security-ai", from, to, gymId));

    public Task<List<GymLookupRowModel>?> GetGymsAsync()
        => Http.GetFromJsonAsync<List<GymLookupRowModel>>("api/reports/gyms");

    private static string BuildUrl(string baseUrl, DateTime? from, DateTime? to, long? gymId)
    {
        var qs = new List<string>();
        if (from.HasValue)   qs.Add($"From={Uri.EscapeDataString(from.Value.ToString("O"))}");
        if (to.HasValue)     qs.Add($"To={Uri.EscapeDataString(to.Value.ToString("O"))}");
        if (gymId.HasValue)  qs.Add($"GymId={gymId.Value}");
        return qs.Count == 0 ? baseUrl : $"{baseUrl}?{string.Join("&", qs)}";
    }
}
