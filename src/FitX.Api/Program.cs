using System.Globalization;
using System.Threading.RateLimiting;
using FitX.Api.Health;
using FitX.Api.Middleware;
using FitX.Api.Realtime;
using FitX.Application;
using FitX.Application.Realtime;
using FitX.Application.Validation.Auth;
using FitX.Infrastructure;
using FitX.Infrastructure.Persistence;
using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.OpenApi.Models;
using Serilog;

// ---- Bootstrap logger (catches startup failures BEFORE the host is built) ----
Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .Enrich.FromLogContext()
    .WriteTo.Console(outputTemplate:
        "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj} {Properties:j}{NewLine}{Exception}")
    .CreateBootstrapLogger();

var builder = WebApplication.CreateBuilder(args);

// ---- Real logger (Stage 3) -------------------------------------------------
// Replaces the default ILogger pipeline. Reads any "Serilog" section from
// appsettings.json so log levels can be tuned without redeploying.
builder.Host.UseSerilog((ctx, services, cfg) => cfg
    .ReadFrom.Configuration(ctx.Configuration)
    .ReadFrom.Services(services)
    .MinimumLevel.Information()
    .MinimumLevel.Override("Microsoft.AspNetCore", Serilog.Events.LogEventLevel.Warning)
    .MinimumLevel.Override("Microsoft.EntityFrameworkCore", Serilog.Events.LogEventLevel.Warning)
    .Enrich.FromLogContext()
    .Enrich.WithProperty("App", "FitX.Api")
    .Enrich.WithProperty("Env", ctx.HostingEnvironment.EnvironmentName)
    .WriteTo.Console(outputTemplate:
        "[{Timestamp:HH:mm:ss} {Level:u3}] {SourceContext} {Message:lj} {Properties:j}{NewLine}{Exception}")
    .WriteTo.File(
        path: Path.Combine(AppContext.BaseDirectory, "logs", "fitx-.log"),
        rollingInterval: RollingInterval.Day,
        retainedFileCountLimit: 14,
        outputTemplate:
            "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] {TraceId} {SourceContext} {Message:lj} {Properties:j}{NewLine}{Exception}"));


builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddApplication();

// ---- Rate limiting (Stage 2) ------------------------------------------------
// Two named policies:
//   "auth"   — 5 requests / 15 min / client IP for login + register + reset.
//   "global" — 200 requests / minute / IP as a safety net everywhere else.
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.OnRejected = async (ctx, ct) =>
    {
        if (ctx.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retry))
            ctx.HttpContext.Response.Headers.RetryAfter = ((int)retry.TotalSeconds).ToString(CultureInfo.InvariantCulture);
        ctx.HttpContext.Response.ContentType = "application/json";
        await ctx.HttpContext.Response.WriteAsync(
            "{\"error\":\"Too many requests. Slow down and try again shortly.\"}", ct);
    };

    o.AddPolicy("auth", ctx =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(15),
                QueueLimit = 0,
                AutoReplenishment = true
            }));

    o.AddPolicy("global", ctx =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 200,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
});

// ---- Validation + ProblemDetails (Stage 6) ---------------------------------
// FluentValidation runs after model binding; failures become ValidationProblemDetails.
// AddProblemDetails() makes ASP.NET Core return RFC 7807 problem+json on ALL error paths
// (400 from model binding, 404 fallback, 500 from unhandled exceptions, …) with a
// consistent shape. ApiErrors.EnsureOkAsync on the client already understands this format.
builder.Services.AddValidatorsFromAssemblyContaining<RegisterRequestValidator>();

builder.Services.AddProblemDetails(opts =>
{
    opts.CustomizeProblemDetails = ctx =>
    {
        ctx.ProblemDetails.Extensions["traceId"] = ctx.HttpContext.TraceIdentifier;
        ctx.ProblemDetails.Extensions["timestamp"] = DateTime.UtcNow.ToString("O");
    };
});

// Make the built-in [ApiController] 400 response carry our customizations + correlation id.
builder.Services.Configure<ApiBehaviorOptions>(opts =>
{
    opts.InvalidModelStateResponseFactory = ctx =>
    {
        var problem = new ValidationProblemDetails(ctx.ModelState)
        {
            Title = "One or more validation errors occurred.",
            Type = "https://tools.ietf.org/html/rfc9110#section-15.5.1",
            Status = StatusCodes.Status400BadRequest,
            Detail = "See the 'errors' dictionary for field-level messages.",
            Instance = ctx.HttpContext.Request.Path
        };
        problem.Extensions["traceId"] = ctx.HttpContext.TraceIdentifier;
        return new BadRequestObjectResult(problem) { ContentTypes = { "application/problem+json" } };
    };
});

// ---- Health checks (Stage 4) -----------------------------------------------
// Two endpoints:
//   GET /healthz       → liveness   (process responds; for load balancer / docker HEALTHCHECK)
//   GET /healthz/ready → readiness  (DB reachable + AI provider configured; for Kubernetes readinessProbe)
// Tag-based filtering at the endpoint level keeps liveness from doing DB I/O on every probe.
builder.Services.AddHealthChecks()
    .AddCheck("self", () => HealthCheckResult.Healthy("Process is up."), tags: new[] { "live" })
    .AddDbContextCheck<FitCoatchDbContext>(
        name: "sql-server",
        failureStatus: HealthStatus.Unhealthy,
        tags: new[] { "ready" })
    .AddCheck<AiProviderHealthCheck>(
        name: "ai-provider",
        failureStatus: HealthStatus.Degraded,
        tags: new[] { "ready" });

// ---- SignalR (Stage 10) -----------------------------------------------------
// One hub at /hubs/notifications, JWT-auth via query-string for WebSocket upgrades.
// See Realtime/NotificationsHub.cs for the strongly-typed client surface.
builder.Services.AddSignalR(opts =>
{
    opts.EnableDetailedErrors = builder.Environment.IsDevelopment();
    opts.KeepAliveInterval = TimeSpan.FromSeconds(15);
    opts.ClientTimeoutInterval = TimeSpan.FromSeconds(40);
});
builder.Services.AddScoped<INotificationPublisher, SignalRNotificationPublisher>();

// JWT bearer auth normally reads the Authorization header. WebSocket upgrade
// requests can't send custom headers, so SignalR clients pass the token as
// ?access_token=... — we copy it into the context here. This is the standard
// pattern from the ASP.NET Core docs.
builder.Services.Configure<Microsoft.AspNetCore.Authentication.JwtBearer.JwtBearerOptions>(
    Microsoft.AspNetCore.Authentication.JwtBearer.JwtBearerDefaults.AuthenticationScheme,
    options =>
    {
        options.Events ??= new Microsoft.AspNetCore.Authentication.JwtBearer.JwtBearerEvents();
        var prevOnMessage = options.Events.OnMessageReceived;
        options.Events.OnMessageReceived = async ctx =>
        {
            if (prevOnMessage != null) await prevOnMessage(ctx);
            var token = ctx.Request.Query["access_token"];
            var path = ctx.HttpContext.Request.Path;
            if (!string.IsNullOrEmpty(token) && path.StartsWithSegments(NotificationsHub.Path))
                ctx.Token = token;
        };
    });

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "FitX API", Version = "v1" });
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.ApiKey,
        Scheme = "Bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Enter 'Bearer {token}'"
    });
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme { Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" } },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

// Ensure wwwroot/uploads exists so static files middleware can serve uploaded images.
{
    var webRoot = app.Environment.WebRootPath ?? Path.Combine(app.Environment.ContentRootPath, "wwwroot");
    Directory.CreateDirectory(Path.Combine(webRoot, "uploads", "gyms"));
    Directory.CreateDirectory(Path.Combine(webRoot, "uploads", "users"));
    Directory.CreateDirectory(Path.Combine(webRoot, "uploads", "exercises"));
    Directory.CreateDirectory(Path.Combine(webRoot, "uploads", "diet"));
    Directory.CreateDirectory(Path.Combine(webRoot, "uploads", "general"));
}

if (app.Environment.IsDevelopment())
{
    app.UseWebAssemblyDebugging();
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseMiddleware<ExceptionMiddleware>();
app.UseHttpsRedirection();

// One structured log line per request — method, status code, elapsed ms, TraceId.
// Auth-failure requests still log so you can see attack patterns.
app.UseSerilogRequestLogging(opts =>
{
    opts.MessageTemplate = "HTTP {RequestMethod} {RequestPath} → {StatusCode} in {Elapsed:0.0} ms";
    opts.EnrichDiagnosticContext = (diag, http) =>
    {
        diag.Set("ClientIp", http.Connection.RemoteIpAddress?.ToString() ?? "");
        diag.Set("UserAgent", http.Request.Headers.UserAgent.ToString());
        if (http.User?.Identity?.IsAuthenticated == true)
            diag.Set("UserName", http.User.Identity.Name ?? "");
    };
});

app.UseBlazorFrameworkFiles();

// Custom static-files options so PWA assets get the right Content-Type and headers.
// Without this:
//   - manifest.webmanifest may be served as text/plain → some browsers ignore it.
//   - service-worker.js may be cached too aggressively, blocking updates.
app.UseStaticFiles(new StaticFileOptions
{
    ContentTypeProvider = new Microsoft.AspNetCore.StaticFiles.FileExtensionContentTypeProvider
    {
        Mappings =
        {
            [".webmanifest"] = "application/manifest+json",
            [".svg"]         = "image/svg+xml"
        }
    },
    OnPrepareResponse = ctx =>
    {
        var name = ctx.File.Name;

        // Service worker file MUST always revalidate so a new deploy reaches users.
        // (The cache busting INSIDE the SW handles asset versioning.)
        if (name.Equals("service-worker.js", StringComparison.OrdinalIgnoreCase))
        {
            ctx.Context.Response.Headers.CacheControl = "no-cache, no-store, must-revalidate";
            ctx.Context.Response.Headers["Service-Worker-Allowed"] = "/";
        }

        // Shell + boot-manifest must never be browser-cached. After the RCL split
        // we saw the browser using a cached index.html that still referenced the
        // pre-refactor /icons/ paths, and a cached blazor.boot.json whose hashes
        // no longer matched the freshly-built .wasm files (causing SRI failures).
        // The .wasm files themselves are hashed-name-immutable so the long-lived
        // cache is correct for them.
        if (name.Equals("index.html", StringComparison.OrdinalIgnoreCase)
         || name.Equals("manifest.webmanifest", StringComparison.OrdinalIgnoreCase)
         || name.Equals("blazor.boot.json", StringComparison.OrdinalIgnoreCase)
         || name.Equals("blazor.boot.json.gz", StringComparison.OrdinalIgnoreCase))
        {
            ctx.Context.Response.Headers.CacheControl = "no-cache, no-store, must-revalidate";
            ctx.Context.Response.Headers.Pragma = "no-cache";
            ctx.Context.Response.Headers.Expires = "0";
        }
    }
});

app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

// Anonymous, doesn't go through rate-limit. Liveness only — must be cheap.
app.MapHealthChecks("/healthz", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("live"),
    ResponseWriter = HealthResponseWriter.WriteAsync
}).AllowAnonymous().DisableRateLimiting();

// Readiness — DB + AI provider. Degraded (e.g. Stub AI) returns 200; Unhealthy returns 503.
app.MapHealthChecks("/healthz/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready"),
    ResponseWriter = HealthResponseWriter.WriteAsync,
    ResultStatusCodes =
    {
        [HealthStatus.Healthy]   = StatusCodes.Status200OK,
        [HealthStatus.Degraded]  = StatusCodes.Status200OK,
        [HealthStatus.Unhealthy] = StatusCodes.Status503ServiceUnavailable
    }
}).AllowAnonymous().DisableRateLimiting();

app.MapControllers();

// SignalR — JWT-authenticated; rate limiter disabled because the WebSocket connection
// itself is long-lived (single request, lots of frames).
app.MapHub<NotificationsHub>(NotificationsHub.Path).DisableRateLimiting();

app.MapFallbackToFile("index.html");

try
{
    Log.Information("FitX.Api starting up");
    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "FitX.Api failed to start");
    throw;
}
finally
{
    Log.CloseAndFlush();
}
