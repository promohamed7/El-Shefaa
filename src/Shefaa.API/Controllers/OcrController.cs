using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shefaa.Services.Common;
using Shefaa.Services.Contracts;
using Shefaa.Services.Listings;
using Shefaa.Services.Ocr;

namespace Shefaa.API.Controllers;

/// <summary>Medicine-pack photo reading that pre-fills a listing (BE2-14).</summary>
[ApiController]
[Authorize]
[Route("api/ocr")]
public class OcrController(IPackScanService scans) : ApiControllerBase
{
    /// <summary>
    /// Reads a photo of a medicine pack and suggests the medicine, strength and expiry date.
    /// Photo: JPEG, PNG or WebP, up to 5 MB, never stored. Every value is a suggestion for the donor to confirm.
    /// <c>medicineId</c> is set only when one medicine matched clearly; otherwise pick from <c>candidates</c>.
    /// </summary>
    [HttpPost("pack")]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<PackScanDto>> ScanPack([FromForm] ScanPackForm form, CancellationToken ct)
    {
        var error = ImageRules.Validate(form.Image.ContentType, form.Image.Length);
        if (error is not null) throw new BusinessRuleException(error);

        await using var stream = form.Image.OpenReadStream();
        return Ok(await scans.ScanAsync(stream, ct));
    }
}

/// <summary>Multipart form for the pack photo.</summary>
public class ScanPackForm
{
    /// <summary>Photo of the medicine pack (box front or side with the name, strength and expiry).</summary>
    public IFormFile Image { get; set; } = null!;
}