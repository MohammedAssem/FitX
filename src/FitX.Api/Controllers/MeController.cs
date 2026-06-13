using System.Security.Claims;
using FitX.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FitX.Api.Controllers;

/// <summary>
/// "Me" — endpoints scoped to the authenticated user themselves.
/// Currently houses the GDPR data-portability + erasure endpoints; future
/// self-service routes (change my email, update my timezone, …) will land here.
/// </summary>
[ApiController]
[Authorize]
[Route("api/users/me")]
public class MeController : ControllerBase
{
    private readonly IUserDataService _data;
    public MeController(IUserDataService data) => _data = data;

    private long? UserId
    {
        get
        {
            var raw = User.FindFirstValue(ClaimTypes.NameIdentifier)
                   ?? User.FindFirstValue(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub);
            return long.TryParse(raw, out var v) ? v : null;
        }
    }

    /// <summary>GDPR Article 15 — download everything we hold on you, as JSON.</summary>
    [HttpPost("export")]
    public async Task<IActionResult> Export(CancellationToken ct)
    {
        if (UserId is not { } uid) return Unauthorized();
        var r = await _data.ExportAsync(uid, ct);
        if (!r.Succeeded) return BadRequest(new { r.Error });

        var filename = $"fitx-user-{uid}-export-{DateTime.UtcNow:yyyyMMddHHmmss}.json";
        return File(r.Data!, "application/json", filename);
    }

    /// <summary>
    /// GDPR Article 17 — anonymise the account.
    /// Personal columns on the Users row are wiped; refresh tokens revoked;
    /// audit history kept with the user's PII stripped. Workout / nutrition
    /// history stays as anonymous statistical data.
    /// </summary>
    [HttpPost("delete")]
    public async Task<IActionResult> DeleteMe(CancellationToken ct)
    {
        if (UserId is not { } uid) return Unauthorized();
        var r = await _data.AnonymizeAndDeleteAsync(uid, ct);
        return r.Succeeded ? Ok(r.Data) : BadRequest(new { r.Error });
    }
}
