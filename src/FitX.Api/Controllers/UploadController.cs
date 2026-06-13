using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FitX.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/upload")]
public class UploadController : ControllerBase
{
    private static readonly string[] AllowedFolders = { "gyms", "users", "exercises", "diet", "general" };
    private static readonly HashSet<string> AllowedExt = new(StringComparer.OrdinalIgnoreCase)
        { ".jpg", ".jpeg", ".png", ".webp", ".gif", ".svg" };
    private const long MaxBytes = 5 * 1024 * 1024; // 5 MB

    private readonly IWebHostEnvironment _env;
    private readonly ILogger<UploadController> _logger;

    public UploadController(IWebHostEnvironment env, ILogger<UploadController> logger)
    {
        _env = env;
        _logger = logger;
    }

    [HttpPost("image")]
    [RequestSizeLimit(MaxBytes)]
    public async Task<IActionResult> UploadImage(IFormFile? file, [FromQuery] string folder = "general", CancellationToken ct = default)
    {
        if (file == null || file.Length == 0)
            return BadRequest(new { error = "No file provided" });
        if (file.Length > MaxBytes)
            return BadRequest(new { error = $"File too large (max {MaxBytes / 1024 / 1024} MB)" });

        var ext = Path.GetExtension(file.FileName);
        if (!AllowedExt.Contains(ext))
            return BadRequest(new { error = $"Unsupported file type {ext}" });

        var safeFolder = AllowedFolders.Contains(folder, StringComparer.OrdinalIgnoreCase) ? folder.ToLowerInvariant() : "general";
        var webRoot = _env.WebRootPath ?? Path.Combine(_env.ContentRootPath, "wwwroot");
        var dir = Path.Combine(webRoot, "uploads", safeFolder);
        Directory.CreateDirectory(dir);

        var fileName = $"{Guid.NewGuid():N}{ext.ToLowerInvariant()}";
        var fullPath = Path.Combine(dir, fileName);

        await using (var stream = new FileStream(fullPath, FileMode.Create))
            await file.CopyToAsync(stream, ct);

        var url = $"/uploads/{safeFolder}/{fileName}";
        _logger.LogInformation("Uploaded {File} ({Size} bytes) -> {Url}", file.FileName, file.Length, url);
        return Ok(new { url, fileName, size = file.Length });
    }
}
