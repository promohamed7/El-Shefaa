using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shefaa.Services.Blood;
using Shefaa.Services.Contracts;

namespace Shefaa.API.Controllers;

/// <summary>Blood donation: donor registration, blood requests with radius alerts, and donor responses (BE3-06).</summary>
[ApiController]
[Authorize]
[Route("api/blood")]
public class BloodController(IBloodService blood) : ApiControllerBase
{
    /// <summary>Registers the caller as a blood donor, or updates the registration (type, area, availability, last donation).</summary>
    [HttpPut("donor")]
    public async Task<ActionResult<BloodDonorDto>> RegisterDonor(
        [FromBody] RegisterDonorRequest request,
        [FromServices] IValidator<RegisterDonorRequest> validator,
        CancellationToken ct)
    {
        var check = await validator.ValidateAsync(request, ct);
        if (!check.IsValid) return ValidationFailed(check);

        return Ok(await blood.RegisterDonorAsync(CurrentUserId, request, ct));
    }

    /// <summary>The caller's donor registration and when they can donate again. 404 when not registered.</summary>
    [HttpGet("donor")]
    public async Task<ActionResult<BloodDonorDto>> MyDonor(CancellationToken ct) =>
        Ok(await blood.GetMyDonorAsync(CurrentUserId, ct));

    /// <summary>
    /// Posts a blood request at a hospital. Every available donor with a compatible blood type inside the radius
    /// (default 25 km) who is past the 90-day waiting period is alerted; critical requests also by SMS.
    /// </summary>
    [HttpPost("requests")]
    public async Task<ActionResult<BloodRequestDto>> CreateRequest(
        [FromBody] CreateBloodRequest request,
        [FromServices] IValidator<CreateBloodRequest> validator,
        CancellationToken ct)
    {
        var check = await validator.ValidateAsync(request, ct);
        if (!check.IsValid) return ValidationFailed(check);

        return Created("api/blood/requests/mine", await blood.CreateRequestAsync(CurrentUserId, request, ct));
    }

    /// <summary>The caller's blood requests, newest first, with how many donors were alerted and responded.</summary>
    [HttpGet("requests/mine")]
    public async Task<ActionResult<IReadOnlyList<BloodRequestDto>>> MyRequests(CancellationToken ct) =>
        Ok(await blood.ListMyRequestsAsync(CurrentUserId, ct));

    /// <summary>Open requests the calling donor can answer, most urgent then nearest first. No requester identity is shown.</summary>
    [HttpGet("requests/nearby")]
    public async Task<ActionResult<IReadOnlyList<NearbyBloodRequestDto>>> Nearby(CancellationToken ct) =>
        Ok(await blood.ListNearbyAsync(CurrentUserId, ct));

    /// <summary>The calling donor answers an open request (once). Their name and phone become visible to the requester.</summary>
    [HttpPost("requests/{id:int}/responses")]
    public async Task<IActionResult> Respond(int id, [FromBody] RespondToBloodRequest request, CancellationToken ct)
    {
        await blood.RespondAsync(CurrentUserId, id, request.Message, ct);
        return NoContent();
    }

    /// <summary>The donors who answered one of the caller's requests, nearest first, with their phone numbers.</summary>
    [HttpGet("requests/{id:int}/responses")]
    public async Task<ActionResult<IReadOnlyList<BloodResponderDto>>> Responders(int id, CancellationToken ct) =>
        Ok(await blood.ListRespondersAsync(CurrentUserId, id, ct));

    /// <summary>Closes one of the caller's open requests as fulfilled or cancelled.</summary>
    [HttpPut("requests/{id:int}/close")]
    public async Task<IActionResult> Close(int id, [FromBody] CloseBloodRequest request, CancellationToken ct)
    {
        await blood.CloseRequestAsync(CurrentUserId, id, request.Fulfilled, ct);
        return NoContent();
    }
}
