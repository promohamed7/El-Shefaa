using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shefaa.Core.Enums;
using Shefaa.Services.Contracts;
using Shefaa.Services.Listings;

namespace Shefaa.API.Controllers;

/// <summary>The signed-in donor's own donation listings (BE2-02, FR-009, FR-010).</summary>
[ApiController]
[Authorize]
[Route("api/listings")]
public class ListingsController(IListingService listings) : ApiControllerBase
{
    /// <summary>Creates a donation listing (medicine or equipment). The new listing starts as Available.</summary>
    [HttpPost]
    public async Task<ActionResult<ListingDto>> Create(
        [FromBody] CreateListingRequest request,
        [FromServices] IValidator<CreateListingRequest> validator,
        CancellationToken ct)
    {
        var check = await validator.ValidateAsync(request, ct);
        if (!check.IsValid) return ValidationFailed(check);

        var created = await listings.CreateAsync(CurrentUserId, request, ct);
        return Created($"api/listings/mine/{created.Id}", created);
    }

    /// <summary>Lists the caller's listings, newest first. Optionally filter by status.</summary>
    /// <param name="status">Only listings in this state, e.g. Available or Completed.</param>
    [HttpGet("mine")]
    public async Task<ActionResult<IReadOnlyList<ListingDto>>> ListMine([FromQuery] ListingStatus? status, CancellationToken ct) =>
        Ok(await listings.ListMineAsync(CurrentUserId, status, ct));

    /// <summary>Gets one of the caller's listings. Returns 404 for a listing that is missing or owned by someone else.</summary>
    [HttpGet("mine/{id:int}")]
    public async Task<ActionResult<ListingDto>> GetMine(int id, CancellationToken ct) =>
        Ok(await listings.GetMineAsync(CurrentUserId, id, ct));

    /// <summary>The caller's impact counter: completed, active and total donations.</summary>
    [HttpGet("mine/impact")]
    public async Task<ActionResult<DonorImpactDto>> Impact(CancellationToken ct) =>
        Ok(await listings.GetImpactAsync(CurrentUserId, ct));

    /// <summary>Edits an Available or Paused listing the caller owns. Returns 409 for any other state.</summary>
    [HttpPut("{id:int}")]
    public async Task<ActionResult<ListingDto>> Update(
        int id,
        [FromBody] UpdateListingRequest request,
        [FromServices] IValidator<UpdateListingRequest> validator,
        CancellationToken ct)
    {
        var check = await validator.ValidateAsync(request, ct);
        if (!check.IsValid) return ValidationFailed(check);

        return Ok(await listings.UpdateAsync(CurrentUserId, id, request, ct));
    }

    /// <summary>Cancels an Available or Paused listing the caller owns. The listing stays in the history as Cancelled.</summary>
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Cancel(int id, CancellationToken ct)
    {
        await listings.CancelAsync(CurrentUserId, id, ct);
        return NoContent();
    }
}