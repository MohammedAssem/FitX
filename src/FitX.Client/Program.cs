using Blazored.LocalStorage;
using FitX.Client;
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

builder.Services.AddScoped<CultureService>();

// TokenStore is now resolved via DI by both auth handlers (the older
// `new TokenStore(local)` direct-construction was removed when the RCL
// split happened). No TokenStoreOptions is registered here, so the
// store falls back to its built-in "fitx.*" key set — preserving
// every already-deployed FitX.Client session unchanged.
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

// SignalR realtime (Stage 10) — singleton-per-circuit so connect/disconnect
// state survives navigation between Razor pages.
builder.Services.AddScoped<FitX.Client.Realtime.NavigationManagerProxy>();
builder.Services.AddScoped<FitX.Client.Realtime.RealtimeService>();

var host = builder.Build();

var culture = host.Services.GetRequiredService<CultureService>();
await culture.InitAsync();

await host.RunAsync();
