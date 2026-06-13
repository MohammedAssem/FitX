using FitX.Application.DTOs.Reports;
using FitX.Application.Services;
using FitX.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FitX.Api.Controllers;

/// <summary>
/// Powers the SuperAdmin /reports dashboard. Every endpoint is locked to
/// the SuperAdmin role because the aggregations span all tenants — a Gym
/// Admin who could call these endpoints would see cross-gym data.
///
/// /bundle is the page-load convenience: one round trip returns every zone.
/// The individual section endpoints are used by the filter bar to refresh
/// one zone at a time without re-querying the full bundle.
/// </summary>
[ApiController]
[Authorize(Roles = UserRole.SuperAdmin)]
[Route("api/reports")]
public class ReportsController : ControllerBase
{
    private readonly IReportsService _service;
    public ReportsController(IReportsService service) => _service = service;

    /// <summary>One-shot payload: every zone in a single response.</summary>
    [HttpGet("bundle")]
    public async Task<IActionResult> GetBundle([FromQuery] ReportQuery query, CancellationToken ct)
        => Ok(await _service.GetBundleAsync(query, ct));

    [HttpGet("kpis")]
    public async Task<IActionResult> GetKpis([FromQuery] ReportQuery query, CancellationToken ct)
        => Ok(await _service.GetKpisAsync(query, ct));

    [HttpGet("health")]
    public async Task<IActionResult> GetHealth([FromQuery] ReportQuery query, CancellationToken ct)
        => Ok(await _service.GetHealthAsync(query, ct));

    [HttpGet("trends")]
    public async Task<IActionResult> GetTrends([FromQuery] ReportQuery query, CancellationToken ct)
        => Ok(await _service.GetTrendsAsync(query, ct));

    [HttpGet("leaderboards")]
    public async Task<IActionResult> GetLeaderboards([FromQuery] ReportQuery query, CancellationToken ct)
        => Ok(await _service.GetLeaderboardsAsync(query, ct));

    [HttpGet("segmentation")]
    public async Task<IActionResult> GetSegmentation([FromQuery] ReportQuery query, CancellationToken ct)
        => Ok(await _service.GetSegmentationAsync(query, ct));

    [HttpGet("heatmap")]
    public async Task<IActionResult> GetHeatmap([FromQuery] ReportQuery query, CancellationToken ct)
        => Ok(await _service.GetHeatmapAsync(query, ct));

    [HttpGet("security-ai")]
    public async Task<IActionResult> GetSecurityAi([FromQuery] ReportQuery query, CancellationToken ct)
        => Ok(await _service.GetSecurityAiAsync(query, ct));

    /// <summary>Lookup list for the global gym filter dropdown.</summary>
    [HttpGet("gyms")]
    public async Task<IActionResult> GetGyms(CancellationToken ct)
        => Ok(await _service.GetGymLookupAsync(ct));
}
