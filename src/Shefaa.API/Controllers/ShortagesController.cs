using Microsoft.AspNetCore.Mvc;
using Shefaa.Services.Contracts;
using Shefaa.Services.Shortages;

namespace Shefaa.API.Controllers;

/// <summary>Public shortage heatmap per governorate (BE3-10, FR-052). No sign-in required: only counts are returned.</summary>
[ApiController]
[Route("api/shortages")]
public class ShortagesController(IShortageService shortages) : ApiControllerBase
{
    /// <summary>
    /// Demand (active medicine needs by urgency, open blood requests) and supply (available listings) per governorate,
    /// worst first. <c>intensity</c> (0–1) is the colour for the map. Pass <c>medicineId</c> to see one medicine.
    /// Clients may cache the response for 5 minutes.
    /// </summary>
    [HttpGet("heatmap")]
    [ResponseCache(Duration = 300)]
    [ProducesResponseType<ShortageHeatmapDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ShortageHeatmapDto>> Heatmap([FromQuery] int? medicineId, CancellationToken ct) =>
        Ok(await shortages.GetHeatmapAsync(medicineId, ct));
}
