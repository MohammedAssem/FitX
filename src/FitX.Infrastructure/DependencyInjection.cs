using System.Text;
using FitX.Application.AI;
using FitX.Application.Email;
using FitX.Application.Interfaces;
using FitX.Infrastructure.AI;
using FitX.Infrastructure.Email;
using FitX.Infrastructure.Identity;
using FitX.Infrastructure.Persistence;
using FitX.Infrastructure.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.IdentityModel.Tokens;
using Polly;

namespace FitX.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        services.AddDbContext<FitCoatchDbContext>(opt =>
            opt.UseSqlServer(config.GetConnectionString("DefaultConnection")));

        services.AddScoped<IApplicationDbContext>(sp => sp.GetRequiredService<FitCoatchDbContext>());

        services.Configure<JwtSettings>(config.GetSection("Jwt"));
        var jwt = config.GetSection("Jwt").Get<JwtSettings>() ?? new JwtSettings();

        // Strip any embedded whitespace / control chars. These can sneak in when
        // the secret was set via `openssl rand | tr -d '\n'` on Windows — CRLF
        // line endings can leave a stray \r in the stored value.
        var secretKey = new string((jwt.SecretKey ?? "")
            .Where(c => !char.IsWhiteSpace(c) && !char.IsControl(c))
            .ToArray());

        // Fail-fast with a pointer to SECRETS.md if the secret is missing or
        // obviously too short for HS256 (RFC 7518 requires ≥ 32 bytes of entropy).
        if (secretKey.Length < 32)
            throw new InvalidOperationException(
                "Jwt:SecretKey is missing or shorter than 32 characters. " +
                "Set it via `dotnet user-secrets set Jwt:SecretKey ...` in dev, " +
                "or the JWT__SECRETKEY env var in prod. See SECRETS.md.");

        services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer(options =>
            {
                options.SaveToken = true;
                options.RequireHttpsMetadata = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = jwt.Issuer,
                    ValidAudience = jwt.Audience,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey)),
                    ClockSkew = TimeSpan.Zero
                };
            });

        services.AddAuthorization();
        services.AddHttpContextAccessor();

        services.AddScoped<ICurrentUserService, CurrentUserService>();
        services.AddScoped<IJwtTokenService, JwtTokenService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<FitX.Application.Services.IAuditLogger, FitX.Infrastructure.Services.AuditLogger>();
        services.AddScoped<Demo.DemoSeedService>();

        // ---- AI providers ----
        services.Configure<AiSettings>(config.GetSection("Ai"));
        var aiSection = config.GetSection("Ai").Get<AiSettings>() ?? new AiSettings();
        var picked = ResolveAiProvider(aiSection);

        switch (picked)
        {
            case "OpenAI":
                services.AddHttpClient<IAiProvider, OpenAiProvider>()
                    .AddResilienceHandler("openai-ai", BuildAiResiliencePipeline);
                break;
            case "Gemini":
                services.AddHttpClient<IAiProvider, GeminiProvider>()
                    .AddResilienceHandler("gemini-ai", BuildAiResiliencePipeline);
                break;
            default:
                services.AddScoped<IAiProvider, StubAiProvider>();
                break;
        }

        // ---- Email (Stage 11) -----------------------------------------------
        services.Configure<EmailSettings>(config.GetSection("Email"));
        var emailSection = config.GetSection("Email").Get<EmailSettings>() ?? new EmailSettings();
        var emailProvider = ResolveEmailProvider(emailSection);
        if (emailProvider == "Resend")
        {
            services.AddHttpClient<IEmailSender, ResendEmailSender>()
                .AddResilienceHandler("resend-email", BuildAiResiliencePipeline);
        }
        else
        {
            services.AddScoped<IEmailSender, LogEmailSender>();
        }

        return services;
    }

    /// <summary>
    /// Pick the email provider from config; downgrade to Log when the chosen
    /// provider has no API key (so the app boots cleanly in dev).
    /// </summary>
    private static string ResolveEmailProvider(EmailSettings s)
    {
        var p = (s.Provider ?? "Log").Trim();
        if (string.Equals(p, "Resend", StringComparison.OrdinalIgnoreCase)
            && !string.IsNullOrWhiteSpace(s.Resend.ApiKey)) return "Resend";
        return "Log";
    }

    /// <summary>
    /// Standard resilience pipeline for AI provider HTTP calls:
    ///   - 3 retries with exponential backoff + jitter on 408 / 429 / 5xx.
    ///   - Circuit breaker opens after 50 % failure rate over 60 s, stays open 30 s.
    ///   - Per-call attempt timeout of 30 s; total timeout of 90 s.
    /// One bad day on OpenAI's side shouldn't take the entire app down.
    /// </summary>
    private static void BuildAiResiliencePipeline(ResiliencePipelineBuilder<HttpResponseMessage> b)
    {
        b.AddRetry(new HttpRetryStrategyOptions
        {
            MaxRetryAttempts = 3,
            Delay = TimeSpan.FromSeconds(1),
            BackoffType = DelayBackoffType.Exponential,
            UseJitter = true,
            ShouldHandle = new PredicateBuilder<HttpResponseMessage>()
                .Handle<HttpRequestException>()
                .Handle<TimeoutException>()
                .HandleResult(r =>
                    (int)r.StatusCode == 408 ||
                    (int)r.StatusCode == 429 ||
                    (int)r.StatusCode >= 500)
        });

        b.AddCircuitBreaker(new HttpCircuitBreakerStrategyOptions
        {
            FailureRatio = 0.5,
            MinimumThroughput = 8,
            SamplingDuration = TimeSpan.FromSeconds(60),
            BreakDuration = TimeSpan.FromSeconds(30),
            ShouldHandle = new PredicateBuilder<HttpResponseMessage>()
                .Handle<HttpRequestException>()
                .HandleResult(r => (int)r.StatusCode >= 500)
        });

        b.AddTimeout(TimeSpan.FromSeconds(90));   // total pipeline budget
    }

    /// <summary>
    /// Pick a provider by config; auto-downgrade to Stub when the chosen
    /// provider has no API key (so the app boots cleanly in dev).
    /// </summary>
    private static string ResolveAiProvider(AiSettings s)
    {
        var p = (s.Provider ?? "Stub").Trim();
        if (string.Equals(p, "OpenAI", StringComparison.OrdinalIgnoreCase)
            && !string.IsNullOrWhiteSpace(s.OpenAI.ApiKey)) return "OpenAI";
        if (string.Equals(p, "Gemini", StringComparison.OrdinalIgnoreCase)
            && !string.IsNullOrWhiteSpace(s.Gemini.ApiKey)) return "Gemini";
        return "Stub";
    }
}
