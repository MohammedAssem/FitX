using FitX.Application.DTOs.Notification;
using FitX.Application.Services;
using FitX.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FitX.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/notifications")]
public class NotificationsController : ControllerBase
{
    private readonly INotificationService _service;
    public NotificationsController(INotificationService service) => _service = service;

    [HttpGet]
    public async Task<IActionResult> GetMine([FromQuery] int take = 50, CancellationToken ct = default)
        => Ok(await _service.GetMineAsync(take, ct));

    [HttpGet("unread-count")]
    public async Task<IActionResult> UnreadCount(CancellationToken ct)
        => Ok(new { count = await _service.GetUnreadCountAsync(ct) });

    [HttpPut("{id:long}/read")]
    public async Task<IActionResult> MarkRead(long id, [FromBody] MarkBoolRequest body, CancellationToken ct)
    {
        var r = await _service.MarkReadAsync(id, body.Value, ct);
        return r.Succeeded ? Ok(r.Data) : BadRequest(new { r.Error });
    }

    [HttpPost("mark-all-read")]
    public async Task<IActionResult> MarkAllRead(CancellationToken ct)
    {
        var r = await _service.MarkAllReadAsync(ct);
        return r.Succeeded ? NoContent() : BadRequest(new { r.Error });
    }

    /// <summary>Send a notification to any user — Admin or SuperAdmin only.</summary>
    [HttpPost]
    [Authorize(Roles = $"{UserRole.Admin},{UserRole.SuperAdmin},{UserRole.Coach}")]
    public async Task<IActionResult> Create([FromBody] CreateNotificationRequest request, CancellationToken ct)
    {
        var r = await _service.CreateAsync(request, ct);
        return r.Succeeded ? Ok(r.Data) : BadRequest(new { r.Error });
    }

    public class MarkBoolRequest { public bool Value { get; set; } }
}
