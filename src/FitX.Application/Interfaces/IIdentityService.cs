using FitX.Application.Common;
using FitX.Application.DTOs.Auth;

namespace FitX.Application.Interfaces;

public interface IIdentityService
{
    Task<Result<AuthResponse>> LoginAsync(LoginRequest request, string? ip);
    Task<Result<AuthResponse>> RegisterAsync(RegisterRequest request, string? ip);
    Task<Result<AuthResponse>> RefreshTokenAsync(string refreshToken, string? ip);
    Task<Result> LogoutAsync(string refreshToken);
}
