using FitX.Application.Common;
using FitX.Application.DTOs.Auth;

namespace FitX.Application.Interfaces;

public interface IAuthService
{
    Task<Result<AuthResponse>> LoginAsync(LoginRequest request, string? ip, CancellationToken ct = default);
    Task<Result<AuthResponse>> RegisterAsync(RegisterRequest request, string? ip, CancellationToken ct = default);
    Task<Result<AuthResponse>> RefreshTokenAsync(string refreshToken, string? ip, CancellationToken ct = default);
    Task<Result> LogoutAsync(string refreshToken, CancellationToken ct = default);
    Task<Result<ForgotPasswordResponse>> RequestPasswordResetAsync(ForgotPasswordRequest request, string? ip, bool exposeDevToken, CancellationToken ct = default);
    Task<Result> ResetPasswordAsync(ResetPasswordRequest request, CancellationToken ct = default);

    /// <summary>Issue a fresh verification token for the supplied user and email it.</summary>
    Task<Result> SendEmailVerificationAsync(long userId, string? ip, CancellationToken ct = default);
    /// <summary>Consume a verification token and mark the user as verified.</summary>
    Task<Result> VerifyEmailAsync(string token, CancellationToken ct = default);
}
