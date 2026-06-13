using FitX.Application.Common;
using FitX.Application.DTOs.Auth;
using FitX.Application.Email;
using FitX.Application.Interfaces;
using FitX.Domain.Entities;
using FitX.Domain.Enums;
using FitX.Infrastructure.Email;
using FitX.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FitX.Infrastructure.Identity;

public class AuthService : IAuthService
{
    private readonly FitCoatchDbContext _db;
    private readonly IJwtTokenService _jwt;
    private readonly JwtSettings _settings;
    private readonly IEmailSender _email;
    private readonly EmailSettings _emailSettings;
    private readonly ILogger<AuthService> _log;

    public AuthService(
        FitCoatchDbContext db,
        IJwtTokenService jwt,
        IOptions<JwtSettings> settings,
        IEmailSender email,
        IOptions<EmailSettings> emailSettings,
        ILogger<AuthService> log)
    {
        _db = db;
        _jwt = jwt;
        _settings = settings.Value;
        _email = email;
        _emailSettings = emailSettings.Value;
        _log = log;
    }

    // Lockout policy: 5 consecutive failures → 15-minute lock. Tweak via consts.
    private const int MaxFailedLogins = 5;
    private static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);

    public async Task<Result<AuthResponse>> LoginAsync(LoginRequest request, string? ip, CancellationToken ct = default)
    {
        var input = request.EmailOrPhone.Trim();
        var user = await _db.Users
            .Include(u => u.Gym)
            .Include(u => u.Coach)
            .Include(u => u.Trainee)
            .FirstOrDefaultAsync(u => (u.Email != null && u.Email == input) || u.PhoneNumber == input, ct);

        // Generic message — never confirm which half (user/password) was wrong.
        if (user == null) return Result<AuthResponse>.Failure("Invalid credentials");
        if (!user.IsActive) return Result<AuthResponse>.Failure("Account pending approval");

        // 1) Lockout window?
        if (user.LockoutUntil.HasValue && user.LockoutUntil.Value > DateTime.UtcNow)
        {
            var remaining = user.LockoutUntil.Value - DateTime.UtcNow;
            return Result<AuthResponse>.Failure(
                $"Account temporarily locked. Try again in {Math.Ceiling(remaining.TotalMinutes):0} minute(s).");
        }

        // 2) Password check
        if (!BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
        {
            user.FailedLoginCount++;
            if (user.FailedLoginCount >= MaxFailedLogins)
            {
                user.LockoutUntil = DateTime.UtcNow.Add(LockoutDuration);
                user.FailedLoginCount = 0;   // reset so the count restarts after unlock
                await _db.SaveChangesAsync(ct);
                return Result<AuthResponse>.Failure(
                    $"Too many failed attempts. Account locked for {LockoutDuration.TotalMinutes:0} minutes.");
            }
            await _db.SaveChangesAsync(ct);
            return Result<AuthResponse>.Failure("Invalid credentials");
        }

        // 3) Success — reset lockout state and stamp last login.
        user.FailedLoginCount = 0;
        user.LockoutUntil = null;
        user.LastLoginAt = DateTime.UtcNow;
        user.LastLoginIp = ip;
        await _db.SaveChangesAsync(ct);

        return await IssueTokensAsync(user, ip, ct);
    }

    public async Task<Result<AuthResponse>> RegisterAsync(RegisterRequest request, string? ip, CancellationToken ct = default)
    {
        if (await _db.Users.AnyAsync(u =>
                u.PhoneNumber == request.PhoneNumber ||
                (request.Email != null && u.Email == request.Email), ct))
            return Result<AuthResponse>.Failure("Phone or email already registered");

        if (!await _db.Gyms.AnyAsync(g => g.Id == request.GymId, ct))
            return Result<AuthResponse>.Failure("Invalid gym");

        var roleName = UserRole.All.Contains(request.Role) ? request.Role : UserRole.Trainee;

        // Auto-promotion bootstrap rules:
        //   - System has no users at all  -> first user becomes SuperAdmin (active)
        //   - Gym has no Admin yet        -> first registrant becomes Admin (active)
        //   - Otherwise                    -> requested role (default Trainee), pending approval
        var anyUser = await _db.Users.AnyAsync(ct);
        var hasAdminInGym = await _db.Users.AnyAsync(u =>
            u.GymId == request.GymId && (u.Role == 1 || u.Role == 2) && u.IsActive, ct);

        bool autoActive;
        if (!anyUser)
        {
            roleName = UserRole.SuperAdmin;
            autoActive = true;
        }
        else if (!hasAdminInGym)
        {
            roleName = UserRole.Admin;
            autoActive = true;
        }
        else
        {
            // Self-promotion to Admin/SuperAdmin via register is forbidden.
            if (roleName == UserRole.SuperAdmin || roleName == UserRole.Admin)
                roleName = UserRole.Trainee;
            autoActive = false;
        }

        var roleInt = UserRole.ToInt(roleName);

        var user = new Users
        {
            GymId = request.GymId,
            FullName = request.FullName.Trim(),
            PhoneNumber = request.PhoneNumber.Trim(),
            Email = string.IsNullOrWhiteSpace(request.Email) ? null : request.Email.Trim(),
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            Role = roleInt,
            ProfileImageUrl = request.ProfileImageUrl,
            IsActive = autoActive,
            CreatedAt = DateTime.UtcNow,

            // Profile / fitness fields (FitDb 2026-05-16)
            Age = request.Age,
            Height = request.Height,
            Weight = request.Weight,
            Gender = NullIfBlank(request.Gender),
            Target = NullIfBlank(request.Target),
            LevelOfExperience = NullIfBlank(request.LevelOfExperience)
        };
        _db.Users.Add(user);
        await _db.SaveChangesAsync(ct);

        if (roleName == UserRole.Coach)
        {
            _db.Coaches.Add(new Coach
            {
                GymId = request.GymId,
                UserId = user.Id,
                Bio = request.Bio,
                ExperienceYears = request.ExperienceYears,
                CreatedAt = DateTime.UtcNow
            });
            await _db.SaveChangesAsync(ct);
        }
        else if (roleName == UserRole.Trainee)
        {
            // Trainee table still stores height/weight as decimals; mirror what we
            // captured on Users so legacy queries against Trainees keep working.
            _db.Trainees.Add(new Trainee
            {
                GymId = request.GymId,
                UserId = user.Id,
                Height = request.Height,
                Weight = request.Weight,
                Goal = request.Target,
                CreatedAt = DateTime.UtcNow
            });
            await _db.SaveChangesAsync(ct);
        }

        var loaded = await _db.Users
            .Include(u => u.Gym)
            .Include(u => u.Coach)
            .Include(u => u.Trainee)
            .FirstAsync(u => u.Id == user.Id, ct);

        // Fire-and-forget welcome + verification emails. Failure here mustn't
        // affect the auth response — the user is registered either way.
        await TrySendPostRegisterEmailsAsync(loaded, ip, ct);

        if (!loaded.IsActive)
            return Result<AuthResponse>.Failure("Account created. Awaiting admin approval before you can sign in.");

        return await IssueTokensAsync(loaded, ip, ct);
    }

    private async Task TrySendPostRegisterEmailsAsync(Users user, string? ip, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(user.Email)) return;

        // Welcome email — always sent on register.
        try
        {
            var welcome = EmailTemplates.Welcome(user.Email, user.FullName, _emailSettings.PublicBaseUrl);
            await _email.SendAsync(welcome, ct);
        }
        catch (Exception ex)
        {
            _log.LogWarning(ex, "Welcome email send failed for user {UserId}", user.Id);
        }

        // Verification email — only if not already verified (handles re-registration paths).
        if (user.EmailVerifiedAt.HasValue) return;
        var sendResult = await SendEmailVerificationAsync(user.Id, ip, ct);
        if (!sendResult.Succeeded)
            _log.LogInformation("Verification email at register-time was skipped: {Error}", sendResult.Error);
    }

    public async Task<Result<AuthResponse>> RefreshTokenAsync(string refreshToken, string? ip, CancellationToken ct = default)
    {
        var stored = await _db.RefreshTokens
            .Include(r => r.User).ThenInclude(u => u.Gym)
            .Include(r => r.User).ThenInclude(u => u.Coach)
            .Include(r => r.User).ThenInclude(u => u.Trainee)
            .FirstOrDefaultAsync(r => r.Token == refreshToken, ct);

        if (stored == null || !stored.IsActive)
            return Result<AuthResponse>.Failure("Invalid refresh token");

        stored.RevokedAt = DateTime.UtcNow;
        var newToken = _jwt.CreateRefreshToken();
        stored.ReplacedByToken = newToken;

        _db.RefreshTokens.Add(new RefreshToken
        {
            UserId = stored.UserId,
            Token = newToken,
            ExpiresAt = DateTime.UtcNow.AddDays(_settings.RefreshTokenExpirationDays),
            CreatedAt = DateTime.UtcNow,
            CreatedByIp = ip
        });
        await _db.SaveChangesAsync(ct);

        var roleName = UserRole.ToName(stored.User.Role);
        var (jwt, expiresAt) = _jwt.CreateAccessToken(stored.User, roleName, stored.User.Coach?.Id, stored.User.Trainee?.Id);

        return Result<AuthResponse>.Success(new AuthResponse
        {
            AccessToken = jwt,
            RefreshToken = newToken,
            ExpiresAt = expiresAt,
            User = MapUser(stored.User, roleName)
        });
    }

    public async Task<Result> LogoutAsync(string refreshToken, CancellationToken ct = default)
    {
        var stored = await _db.RefreshTokens.FirstOrDefaultAsync(r => r.Token == refreshToken, ct);
        if (stored == null) return Result.Success();
        stored.RevokedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        return Result.Success();
    }

    public async Task<Result<ForgotPasswordResponse>> RequestPasswordResetAsync(ForgotPasswordRequest request, string? ip, bool exposeDevToken, CancellationToken ct = default)
    {
        var input = (request.EmailOrPhone ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(input))
            return Result<ForgotPasswordResponse>.Success(new ForgotPasswordResponse { Ok = true });

        var user = await _db.Users.FirstOrDefaultAsync(
            u => (u.Email != null && u.Email == input) || u.PhoneNumber == input, ct);

        // Always return Ok=true so an attacker can't probe which emails/phones exist.
        var response = new ForgotPasswordResponse { Ok = true };

        if (user != null && user.IsActive)
        {
            // Invalidate prior unused tokens for this user.
            var prior = await _db.PasswordResetTokens
                .Where(p => p.UserId == user.Id && p.UsedAt == null && p.ExpiresAt > DateTime.UtcNow)
                .ToListAsync(ct);
            foreach (var p in prior) p.UsedAt = DateTime.UtcNow;

            var rawToken = GenerateUrlSafeToken();
            _db.PasswordResetTokens.Add(new PasswordResetToken
            {
                UserId = user.Id,
                Token = rawToken,
                ExpiresAt = DateTime.UtcNow.AddHours(1),
                CreatedAt = DateTime.UtcNow,
                RequestIp = ip
            });
            await _db.SaveChangesAsync(ct);

            // Actually email the reset link. Failure is intentionally not surfaced
            // to the caller — the response stays Ok=true so this endpoint can't be
            // used to probe which emails exist on the system.
            if (!string.IsNullOrWhiteSpace(user.Email))
            {
                var link = $"{_emailSettings.PublicBaseUrl.TrimEnd('/')}/reset-password?token={Uri.EscapeDataString(rawToken)}";
                var msg = EmailTemplates.PasswordReset(user.Email, user.FullName, link);
                var result = await _email.SendAsync(msg, ct);
                if (!result.Succeeded)
                    _log.LogWarning("Password-reset email send failed for {Email} via {Provider}: {Error}",
                        user.Email, _email.Name, result.Error);
            }
            else
            {
                _log.LogInformation("Password-reset requested for user {UserId} but no email on file — only dev-token available.", user.Id);
            }

            // Dev-only convenience: still return the token in non-Production so QA
            // / Postman flows don't need a real mailbox.
            if (exposeDevToken) response.DevToken = rawToken;
        }

        return Result<ForgotPasswordResponse>.Success(response);
    }

    public async Task<Result> ResetPasswordAsync(ResetPasswordRequest request, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.Token) || string.IsNullOrWhiteSpace(request.NewPassword))
            return Result.Failure("Token and new password are required");
        if (request.NewPassword.Length < 6)
            return Result.Failure("Password must be at least 6 characters");

        var token = await _db.PasswordResetTokens
            .Include(t => t.User)
            .FirstOrDefaultAsync(t => t.Token == request.Token, ct);

        if (token == null || !token.IsActive)
            return Result.Failure("Invalid or expired reset token");

        token.User.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword);
        token.UsedAt = DateTime.UtcNow;

        // Invalidate all existing refresh tokens — this is a credentials change.
        var refreshes = await _db.RefreshTokens
            .Where(r => r.UserId == token.UserId && r.RevokedAt == null)
            .ToListAsync(ct);
        foreach (var r in refreshes) r.RevokedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync(ct);
        return Result.Success();
    }

    public async Task<Result> SendEmailVerificationAsync(long userId, string? ip, CancellationToken ct = default)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId, ct);
        if (user == null) return Result.Failure("User not found");
        if (string.IsNullOrWhiteSpace(user.Email)) return Result.Failure("This account has no email on file");
        if (user.EmailVerifiedAt.HasValue) return Result.Failure("Email is already verified");

        // Invalidate prior unused tokens.
        var prior = await _db.EmailVerificationTokens
            .Where(t => t.UserId == userId && t.UsedAt == null && t.ExpiresAt > DateTime.UtcNow)
            .ToListAsync(ct);
        foreach (var t in prior) t.UsedAt = DateTime.UtcNow;

        var rawToken = GenerateUrlSafeToken();
        _db.EmailVerificationTokens.Add(new EmailVerificationToken
        {
            UserId = user.Id,
            Token = rawToken,
            ExpiresAt = DateTime.UtcNow.AddDays(7),
            CreatedAt = DateTime.UtcNow,
            CreatedByIp = ip
        });
        await _db.SaveChangesAsync(ct);

        var link = $"{_emailSettings.PublicBaseUrl.TrimEnd('/')}/verify-email?token={Uri.EscapeDataString(rawToken)}";
        var msg = EmailTemplates.EmailVerification(user.Email, user.FullName, link);
        var result = await _email.SendAsync(msg, ct);
        if (!result.Succeeded)
        {
            _log.LogWarning("Verification email send failed for {Email} via {Provider}: {Error}",
                user.Email, _email.Name, result.Error);
            return Result.Failure("We couldn't send the verification email right now. Try again in a minute.");
        }
        return Result.Success();
    }

    public async Task<Result> VerifyEmailAsync(string token, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(token)) return Result.Failure("Verification token is required");

        var stored = await _db.EmailVerificationTokens
            .Include(t => t.User)
            .FirstOrDefaultAsync(t => t.Token == token, ct);
        if (stored == null || !stored.IsUsable)
            return Result.Failure("This verification link is invalid or has expired.");

        stored.UsedAt = DateTime.UtcNow;
        if (!stored.User.EmailVerifiedAt.HasValue)
            stored.User.EmailVerifiedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync(ct);
        return Result.Success();
    }

    private static string GenerateUrlSafeToken()
    {
        var bytes = System.Security.Cryptography.RandomNumberGenerator.GetBytes(48);
        return Convert.ToBase64String(bytes)
            .Replace("+", "-").Replace("/", "_").TrimEnd('=');
    }

    private async Task<Result<AuthResponse>> IssueTokensAsync(Users user, string? ip, CancellationToken ct)
    {
        var roleName = UserRole.ToName(user.Role);
        var (jwt, expiresAt) = _jwt.CreateAccessToken(user, roleName, user.Coach?.Id, user.Trainee?.Id);
        var refresh = _jwt.CreateRefreshToken();

        _db.RefreshTokens.Add(new RefreshToken
        {
            UserId = user.Id,
            Token = refresh,
            ExpiresAt = DateTime.UtcNow.AddDays(_settings.RefreshTokenExpirationDays),
            CreatedAt = DateTime.UtcNow,
            CreatedByIp = ip
        });
        await _db.SaveChangesAsync(ct);

        return Result<AuthResponse>.Success(new AuthResponse
        {
            AccessToken = jwt,
            RefreshToken = refresh,
            ExpiresAt = expiresAt,
            User = MapUser(user, roleName)
        });
    }

    private static UserDto MapUser(Users u, string roleName) => new()
    {
        Id = u.Id,
        GymId = u.GymId,
        GymName = u.Gym?.Name,
        FullName = u.FullName,
        PhoneNumber = u.PhoneNumber,
        Email = u.Email,
        ProfileImageUrl = u.ProfileImageUrl,
        Role = roleName,
        CoachId = u.Coach?.Id,
        TraineeId = u.Trainee?.Id,
        IsActive = u.IsActive,
        Age = u.Age,
        Height = u.Height,
        Weight = u.Weight,
        Gender = u.Gender,
        Target = u.Target,
        LevelOfExperience = u.LevelOfExperience,
        EmailVerifiedAt = u.EmailVerifiedAt
    };

    private static string? NullIfBlank(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
}
