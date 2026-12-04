using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shefaa.Core.Enums;
using Shefaa.Services.Contracts;
using Shefaa.Services.Needs;

namespace Shefaa.API.Controllers;

/// <summary>"Medicine Needed" requests with urgency (BE2-13, FR-022).</summary>
[ApiController]
[Authorize]
[Route("api/needs")]
public class NeedsController(INeedService needs) : ApiControllerBase
{
    /// <summary>
    /// Posts a "Medicine Needed" request. Lat and lng go together; the radius (default 25 km) needs them.
    /// Limits: one active request per medicine and at most 5 active requests per user.
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<NeedDto>> Create(
        [FromBody] CreateNeedRequest request,
        [FromServices] IValidator<CreateNeedRequest> validator,
        CancellationToken ct)
    {
        var check = await validator.ValidateAsync(request, ct);
        if (!check.IsValid) return ValidationFailed(check);

        return Created("api/needs/mine", await needs.CreateAsync(CurrentUserId, request, ct));
    }

    /// <summary>The caller's own requests, newest first.</summary>
    /// <param name="status">Active or Fulfilled.</param>
    /// <param name="ct">Cancels the request when the client disconnects.</param>
    [HttpGet("mine")]
    public async Task<ActionResult<IReadOnlyList<NeedDto>>> Mine([FromQuery] NeedStatus? status, CancellationToken ct) =>
        Ok(await needs.ListMineAsync(CurrentUserId, status, ct));

    /// <summary>Closes one of the caller's requests because the medicine was found. Returns 409 when it is already closed.</summary>
    [HttpPut("{id:int}/fulfill")]
    public async Task<IActionResult> Fulfill(int id, CancellationToken ct)
    {
        await needs.FulfillAsync(CurrentUserId, id, ct);
        return NoContent();
    }

    /// <summary>
    /// The board donors browse: active requests, most urgent first then newest. It shows the medicine,
    /// urgency and governorate only, never who asked or where exactly.
    /// </summary>
    /// <param name="medicineId">Only this medicine.</param>
    /// <param name="governorate">Only this governorate.</param>
    /// <param name="urgency">Normal, Urgent or Critical.</param>
    /// <param name="ct">Cancels the request when the client disconnects.</param>
    /// <param name="page">Page number, starting at 1.</param>
    /// <param name="pageSize">Items per page (1 to 50).</param>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<PublicNeedDto>>> Board(
        [FromQuery] int? medicineId,
        [FromQuery] string? governorate,
        [FromQuery] NeedUrgency? urgency,
        CancellationToken ct,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20) =>
        Ok(await needs.ListActiveAsync(medicineId, governorate, urgency, page, pageSize, ct));
}