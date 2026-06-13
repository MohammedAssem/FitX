using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using FitX.Application.Interfaces;
using Microsoft.AspNetCore.Http;

namespace FitX.Infrastructure.Services;

public class CurrentUserService : ICurrentUserService
{
    private readonly IHttpContextAccessor _accessor;
    public CurrentUserService(IHttpContextAccessor accessor) => _accessor = accessor;

    private ClaimsPrincipal? Principal => _accessor.HttpContext?.User;

    public long? UserId => GetLong(ClaimTypes.NameIdentifier) ?? GetLong(JwtRegisteredClaimNames.Sub);
    public long? GymId => GetLong("gymId");
    public long? CoachId => GetLong("coachId");
    public long? TraineeId => GetLong("traineeId");
    public string? Role => Principal?.FindFirstValue(ClaimTypes.Role);
    public string? Email => Principal?.FindFirstValue(ClaimTypes.Email) ?? Principal?.FindFirstValue(JwtRegisteredClaimNames.Email);
    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated ?? false;
    public bool IsInRole(string role) => Principal?.IsInRole(role) ?? false;

    private long? GetLong(string claim)
    {
        var raw = Principal?.FindFirstValue(claim);
        return long.TryParse(raw, out var v) ? v : null;
    }
}
