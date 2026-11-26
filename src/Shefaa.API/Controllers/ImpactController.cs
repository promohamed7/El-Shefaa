using Microsoft.AspNetCore.Mvc;
using Shefaa.Services.Impact;

namespace Shefaa.API.Controllers;

/// <summary>Public impact statistics for the landing page (BE1-15). No sign-in required.</summary>
[ApiController]
[Route("api/impact")]
public class ImpactController(IImpactService impact) : ApiControllerBase
{
    /// <summary>Returns the number of donors, verified doctors and verified partners.</summary>
    [HttpGet]
    [ProducesResponseType<ImpactStats>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ImpactStats>> Get(CancellationToken ct)
    {
        return Ok(await impact.GetAsync(ct));
    }
}
