using FitX.Application.DTOs.Contact;
using FitX.Application.Services;
using FitX.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FitX.Api.Controllers;

[ApiController]
[Route("api/contact")]
public class ContactController : ControllerBase
{
    private readonly IContactService _service;
    public ContactController(IContactService service) => _service = service;

    /// <summary>Public endpoint — anyone can submit a contact message.</summary>
    [HttpPost]
    [AllowAnonymous]
    public async Task<IActionResult> Create([FromBody] CreateContactUsRequest request, CancellationToken ct)
    {
        var r = await _service.CreateAsync(request, ct);
        return r.Succeeded ? Ok(r.Data) : BadRequest(new { r.Error });
    }

    /// <summary>Inbox — Admin and SuperAdmin only. Supports search by email + filters + pagination.</summary>
    [HttpGet]
    [Authorize(Roles = $"{UserRole.Admin},{UserRole.SuperAdmin}")]
    public async Task<IActionResult> GetAll([FromQuery] ContactUsQuery query, CancellationToken ct)
        => Ok(await _service.GetAllAsync(query, ct));

    [HttpPut("{id:long}/read")]
    [Authorize(Roles = $"{UserRole.Admin},{UserRole.SuperAdmin}")]
    public async Task<IActionResult> MarkRead(long id, [FromBody] MarkBoolRequest body, CancellationToken ct)
    {
        var r = await _service.MarkReadAsync(id, body.Value, ct);
        return r.Succeeded ? Ok(r.Data) : BadRequest(new { r.Error });
    }

    [HttpPut("{id:long}/handled")]
    [Authorize(Roles = $"{UserRole.Admin},{UserRole.SuperAdmin}")]
    public async Task<IActionResult> MarkHandled(long id, [FromBody] MarkBoolRequest body, CancellationToken ct)
    {
        var r = await _service.MarkHandledAsync(id, body.Value, ct);
        return r.Succeeded ? Ok(r.Data) : BadRequest(new { r.Error });
    }

    [HttpDelete("{id:long}")]
    [Authorize(Roles = $"{UserRole.Admin},{UserRole.SuperAdmin}")]
    public async Task<IActionResult> Delete(long id, CancellationToken ct)
    {
        var r = await _service.DeleteAsync(id, ct);
        return r.Succeeded ? NoContent() : BadRequest(new { r.Error });
    }

    public class MarkBoolRequest { public bool Value { get; set; } }
}
