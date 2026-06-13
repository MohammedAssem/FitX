using FitX.Application.DTOs.Audit;
using FitX.Application.Services;
using FitX.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FitX.Api.Controllers;

[ApiController]
[Authorize(Roles = $"{UserRole.SuperAdmin},{UserRole.Admin}")]
[Route("api/audit-logs")]
public class AuditLogsController : ControllerBase
{
    private readonly IAuditLogQueryService _service;
    public AuditLogsController(IAuditLogQueryService service) => _service = service;

    /// <summary>
    /// Paged audit log. Admins see their gym only; SuperAdmins see everything.
    /// Filter on user, action, entity, time window.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] AuditLogQuery query, CancellationToken ct)
        => Ok(await _service.GetAllAsync(query, ct));
}
