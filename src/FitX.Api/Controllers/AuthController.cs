using System.Security.Claims;
using FitX.Application.DTOs.Auth;
using FitX.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace FitX.Api.Controllers;

[ApiController]
[Route("api/auth")]
[EnableRateLimiting("auth")]   // 5 attempts / 15 min / IP across login + register + forgot/reset password
public class AuthController : ControllerBase
{
    private readonly IAuthService _auth;
    private readonly IHostEnvironment _env;

    public AuthController(IAuthService auth, IHostEnvironment env)
    {
        _auth = auth;
        _env = env;
    }

    private string? Ip =>HttpContext.Connection.RemoteIpAddress?.ToString();

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken ct)
    {
        var r = await _auth.LoginAsync(request, Ip, ct);
        return r.Succeeded ? Ok(r.Data) : Unauthorized(new { r.Error, r.Errors });
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request, CancellationToken ct)
    {
        var r = await _auth.RegisterAsync(request, Ip, ct);
        return r.Succeeded ? Ok(r.Data) : BadRequest(new { r.Error, r.Errors });
    }

    [HttpPost("refresh-token")]
    public async Task<IActionResult> Refresh([FromBody] RefreshTokenRequest request, CancellationToken ct)
    {
        var r = await _auth.RefreshTokenAsync(request.RefreshToken, Ip, ct);
        return r.Succeeded ? Ok(r.Data) : Unauthorized(new { r.Error });
    }

    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> Logout([FromBody] RefreshTokenRequest request, CancellationToken ct)
    {
        await _auth.LogoutAsync(request.RefreshToken, ct);
        return NoContent();
    }

    /// <summary>
    /// Request a password reset. Always returns 200 OK even if the email/phone doesn't exist
    /// (so it can't be used to probe accounts). In non-Production environments, the response
    /// also carries the raw token in <c>devToken</c> so you can test without email integration.
    /// </summary>
    [HttpPost("forgot-password")]
    public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequest request, CancellationToken ct)
    {
        var exposeDevToken = !_env.IsProduction();
        var r = await _auth.RequestPasswordResetAsync(request, Ip, exposeDevToken, ct);
        return r.Succeeded ? Ok(r.Data) : BadRequest(new { r.Error });
    }

    /// <summary>Consume a reset token and set a new password.</summary>
    [HttpPost("reset-password")]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequest request, CancellationToken ct)
    {
        var r = await _auth.ResetPasswordAsync(request, ct);
        return r.Succeeded ? NoContent() : BadRequest(new { r.Error });
    }

    /// <summary>
    /// Send (or resend) a verification email for the current authenticated user.
    /// Rate-limited via the controller-level "auth" policy.
    /// </summary>
    [HttpPost("send-verification")]
    [Authorize]
    public async Task<IActionResult> SendVerification(CancellationToken ct)
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier)
               ?? User.FindFirstValue(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub);
        if (!long.TryParse(raw, out var uid)) return Unauthorized();
        var r = await _auth.SendEmailVerificationAsync(uid, Ip, ct);
        return r.Succeeded ? NoContent() : BadRequest(new { r.Error });
    }

    /// <summary>
    /// Consume a verification token (clicked from the email link).
    /// Anonymous — the token itself is the credential, and it's single-use.
    /// </summary>
    [HttpGet("verify-email")]
    public async Task<IActionResult> VerifyEmail([FromQuery] string token, CancellationToken ct)
    {
        var r = await _auth.VerifyEmailAsync(token, ct);
        return r.Succeeded ? Ok(new { ok = true }) : BadRequest(new { r.Error });
    }
}
