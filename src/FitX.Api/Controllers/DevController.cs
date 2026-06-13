using FitX.Domain.Enums;
using FitX.Infrastructure.Demo;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FitX.Api.Controllers;

/// <summary>
/// Developer-only utilities. Locked to SuperAdmin AND only available
/// when the host is not in Production.
/// </summary>
[ApiController]
[Authorize(Roles = UserRole.SuperAdmin)]
[Route("api/dev")]
public class DevController : ControllerBase
{
    private readonly DemoSeedService _seeder;
    private readonly IHostEnvironment _env;

    public DevController(DemoSeedService seeder, IHostEnvironment env)
    {
        _seeder = seeder;
        _env = env;
    }

    /// <summary>
    /// Inserts realistic example data across every table. Idempotent — rows that
    /// already exist (matched by stable keys: gym slug, phone number, exercise name, …)
    /// are skipped.
    /// </summary>
    /// <remarks>
    /// All seeded users share the password <c>Demo#12345</c>.
    /// Seeded accounts:
    /// <list type="bullet">
    ///   <item>super@gym.com (SuperAdmin, Oxygen Gym)</item>
    ///   <item>admin1@gym.com (Admin, Oxygen Gym) · admin2@gym.com (Admin, Iron Forge)</item>
    ///   <item>coach1@gym.com · coach2@gym.com</item>
    ///   <item>alex@gym.com · sarah@gym.com · james@gym.com · lily@gym.com · marcus@gym.com (Trainees)</item>
    /// </list>
    /// </remarks>
    [HttpPost("seed")]
    public async Task<IActionResult> Seed(CancellationToken ct)
    {
        if (_env.IsProduction())
            return BadRequest(new { error = "Seeding is disabled in Production." });

        var report = await _seeder.SeedAsync(ct);

        return Ok(new
        {
            totalCreated = report.TotalCreated,
            totalSkipped = report.TotalSkipped,
            createdByType = report.CreatedByType,
            skippedByType = report.SkippedByType,
            log = report.Log
        });
    }
}
