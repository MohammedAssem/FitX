using FitX.Application.DTOs.Auth;
using FitX.Application.Email;
using FitX.Domain.Entities;
using FitX.Infrastructure.Email;
using FitX.Infrastructure.Identity;
using FitX.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace FitX.UnitTests.Helpers;

/// <summary>
/// Lightweight composition root for tests. Builds an isolated in-memory
/// FitCoatchDbContext + a real AuthService with stub-or-real dependencies.
/// Each TestHost instance owns its own EF database (unique GUID name) so
/// tests can run in parallel without sharing state.
/// </summary>
public sealed class TestHost : IDisposable
{
    public FitCoatchDbContext Db { get; }
    public AuthService Auth { get; }
    public CapturingEmailSender Email { get; }
    public JwtTokenService Jwt { get; }

    public TestHost()
    {
        var dbOptions = new DbContextOptionsBuilder<FitCoatchDbContext>()
            // Unique DB name per test instance → no cross-test pollution.
            .UseInMemoryDatabase($"FitX-Tests-{Guid.NewGuid()}")
            .ConfigureWarnings(w => w.Ignore(
                Microsoft.EntityFrameworkCore.Diagnostics.InMemoryEventId.TransactionIgnoredWarning))
            .Options;
        Db = new FitCoatchDbContext(dbOptions);

        // Real JWT signing service with a deterministic test key
        // (long enough to clear the 32-char fail-fast guard).
        var jwtSettings = Options.Create(new JwtSettings
        {
            Issuer = "FitX.Tests",
            Audience = "FitX.Tests.Client",
            SecretKey = "test-only-secret-please-do-not-use-in-prod-1234567890ABCDEFGH",
            AccessTokenExpirationMinutes = 60,
            RefreshTokenExpirationDays = 14
        });
        Jwt = new JwtTokenService(jwtSettings);

        Email = new CapturingEmailSender();
        var emailSettings = Options.Create(new EmailSettings
        {
            Provider = "Log",
            FromAddress = "noreply@fitx.test",
            FromName = "FitX Tests",
            PublicBaseUrl = "https://localhost:7100"
        });

        Auth = new AuthService(
            Db,
            Jwt,
            jwtSettings,
            Email,
            emailSettings,
            NullLogger<AuthService>.Instance);
    }

    /// <summary>
    /// Insert a "Gym + Users" baseline so login tests have an existing account.
    /// Returns the user with PasswordHash already set to a fresh BCrypt of <paramref name="rawPassword"/>.
    /// </summary>
    public async Task<Users> SeedActiveUserAsync(
        string email = "alice@test.local",
        string phone = "+15550100",
        string rawPassword = "Secret#12345",
        bool isActive = true)
    {
        var gym = new Gym { Id = 1, Name = "Test Gym", Slug = "test-gym", IsActive = true, CreatedAt = DateTime.UtcNow };
        Db.Gyms.Add(gym);

        var user = new Users
        {
            GymId = gym.Id,
            FullName = "Alice Tester",
            Email = email,
            PhoneNumber = phone,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(rawPassword),
            Role = 4,                  // Trainee
            IsActive = isActive,
            CreatedAt = DateTime.UtcNow,
            FailedLoginCount = 0
        };
        Db.Users.Add(user);
        await Db.SaveChangesAsync();
        return user;
    }

    public LoginRequest MakeLoginRequest(string emailOrPhone, string password) =>
        new() { EmailOrPhone = emailOrPhone, Password = password };

    public void Dispose() => Db.Dispose();
}

/// <summary>Test double for <see cref="IEmailSender"/> that records calls in-memory.</summary>
public sealed class CapturingEmailSender : IEmailSender
{
    public List<EmailMessage> Sent { get; } = new();
    public string Name => "Capturing";
    public Task<EmailResult> SendAsync(EmailMessage message, CancellationToken ct = default)
    {
        Sent.Add(message);
        return Task.FromResult(EmailResult.Ok("test-id"));
    }
}
