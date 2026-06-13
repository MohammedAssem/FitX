using Blazored.LocalStorage;
using FitX.Admin;
using FitX.Client.Auth;
using FitX.Client.Localization;
using FitX.Client.Services;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

var apiBase = builder.Configuration["ApiBaseUrl"] ?? builder.HostEnvironment.BaseAddress;

builder.Services.AddBlazoredLocalStorage();
builder.Services.AddAuthorizationCore();
builder.Services.AddLocalization();

// ---- Per-portal localStorage isolation --------------------------------
// The admin portal keeps its session under "fitx.admin.*" so an admin
// who logged into the athlete portal does NOT auto-grant the admin
// portal access (and vice versa). Same JWT secret on the API side;
// different on-device storage.
builder.Services.AddSingleton(new TokenStoreOptions
{
    AccessTokenKey  = "fitx.admin.access",
    RefreshTokenKey = "fitx.admin.refresh",
    UserKey         = "fitx.admin.user"
});

builder.Services.AddScoped<CultureService>();

// TokenStore is constructed via an explicit factory so DI picks up the
// per-portal TokenStoreOptions registered above (the optional-arg
// constructor pattern is honoured by the container, but explicit is
// clearer and easier to debug).
builder.Services.AddScoped(sp => new TokenStore(
    sp.GetRequiredService<ILocalStorageService>(),
    sp.GetService<TokenStoreOptions>()));

builder.Services.AddScoped<JwtAuthenticationStateProvider>();
builder.Services.AddScoped<AuthenticationStateProvider>(sp => sp.GetRequiredService<JwtAuthenticationStateProvider>());

builder.Services.AddScoped<AuthorizationMessageHandler>();
builder.Services.AddScoped(sp => new HttpClient(sp.GetRequiredService<AuthorizationMessageHandler>())
{
    BaseAddress = new Uri(apiBase)
});

builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<ApiClient>();
builder.Services.AddScoped<ToastService>();
builder.Services.AddScoped<SidebarState>();

// API clients — every controller this portal might hit. We register the
// full set rather than a filtered subset because (a) DI cost is zero
// when not resolved, and (b) shared components (notifications, etc.)
// in the RCL may take dependencies on any of them.
builder.Services.AddScoped<WorkoutClient>();
builder.Services.AddScoped<ExerciseClient>();
builder.Services.AddScoped<ProgressClient>();
builder.Services.AddScoped<GymClient>();
builder.Services.AddScoped<UsersClient>();
builder.Services.AddScoped<ContactClient>();
builder.Services.AddScoped<NotificationsClient>();
builder.Services.AddScoped<UploadClient>();
builder.Services.AddScoped<SubscriptionsClient>();
builder.Services.AddScoped<AssessmentClient>();
builder.Services.AddScoped<AiClient>();
builder.Services.AddScoped<MealPlanClient>();
builder.Services.AddScoped<ReportsClient>();

// SignalR realtime — same proxy + service as the athlete portal.
builder.Services.AddScoped<FitX.Client.Realtime.NavigationManagerProxy>();
builder.Services.AddScoped<FitX.Client.Realtime.RealtimeService>();

var host = builder.Build();

var culture = host.Services.GetRequiredService<CultureService>();
await culture.InitAsync();

await host.RunAsync();
