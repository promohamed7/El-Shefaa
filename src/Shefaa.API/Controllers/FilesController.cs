using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shefaa.Core.Interfaces;

namespace Shefaa.API.Controllers;

/// <summary>Serves stored listing photos while local storage is in use (BE2-02).</summary>
[ApiController]
[AllowAnonymous]
[Route("api/files")]
public class FilesController(IFileStorage storage) : ControllerBase
{
    /// <summary>Gets a stored photo by file name. Returns 404 when it does not exist.</summary>
    [HttpGet("{name}")]
    public async Task<IActionResult> Get(string name, CancellationToken ct)
    {
        var stream = await storage.OpenReadAsync(name, ct);
        if (stream is null) return NotFound();

        var extension = Path.GetExtension(name).ToLowerInvariant();
        if (extension == ".svg")
        {
            // Only the demo seeder writes SVG (uploads accept JPEG, PNG and WebP). Opened directly, it may not run anything.
            Response.Headers.ContentSecurityPolicy = "default-src 'none'; style-src 'unsafe-inline'; sandbox";
        }

        var type = extension switch
        {
            ".svg" => "image/svg+xml",
            ".png" => "image/png",
            ".webp" => "image/webp",
            _ => "image/jpeg",
        };
        return File(stream, type);
    }
}