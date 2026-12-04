using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shefaa.Core.Enums;
using Shefaa.Services.Contracts;
using Shefaa.Services.Listings;
using Shefaa.Services.Common;
using Shefaa.Services.Jobs;
using Hangfire;

namespace Shefaa.API.Controllers;

/// <summary>The signed-in donor's own donation listings (BE2-02, FR-009, FR-010).</summary>
[ApiController]
[Authorize]
[Route("api/listings")]
public class ListingsController(IListingService listings, IBackgroundJobClient jobs) : ApiControllerBase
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

        // BE3-08: tell the seekers waiting for this medicine, in the background so the donor does not wait.
        jobs.Enqueue<IMaintenanceJobs>(j => j.NotifyMatchingNeedsAsync(created.Id, CancellationToken.None));

        return Created($"api/listings/mine/{created.Id}", created);
    }

    /// <summary>Lists the caller's listings, newest first. Optionally filter by status.</summary>
    /// <param name="status">Only listings in this state, e.g. Available or Completed.</param>
    /// <param name="ct">Cancels the request when the client disconnects.</param>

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

    /// <summary>Pauses an Available listing so it stops appearing in search. Returns 409 for any other state.</summary>
    [HttpPut("{id:int}/pause")]
    public async Task<ActionResult<ListingDto>> Pause(int id, CancellationToken ct) =>
        Ok(await listings.PauseAsync(CurrentUserId, id, ct));

    /// <summary>Resumes a Paused listing. The safety rules are checked again (for example the expiry date). Returns 409 for any other state.</summary>
    [HttpPut("{id:int}/resume")]
    public async Task<ActionResult<ListingDto>> Resume(int id, CancellationToken ct) =>
        Ok(await listings.ResumeAsync(CurrentUserId, id, ct));


    /// <summary>
    /// Gets a listing as other users see it: the district, never the exact address (FR-014).
    /// Pass lat and lng to get the distance in km. Returns 404 for listings that are not available.
    /// </summary>
    /// <param name="id">Listing id.</param>
    /// <param name="lat">Caller's latitude (-90 to 90). Send together with lng.</param>
    /// <param name="lng">Caller's longitude (-180 to 180). Send together with lat.</param>
    /// <param name="ct">Cancels the request when the client disconnects.</param>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<PublicListingDto>> GetPublic(
        int id, [FromQuery] double? lat, [FromQuery] double? lng, CancellationToken ct)
    {
        if ((lat is null) != (lng is null))
        {
            throw new BusinessRuleException("Send both lat and lng, or neither.");
        }

        if (lat is < -90 or > 90 || lng is < -180 or > 180)
        {
            throw new BusinessRuleException("lat must be between -90 and 90, and lng between -180 and 180.");
        }

        return Ok(await listings.GetPublicAsync(id, lat, lng, ct));
    }

    /// <summary>
    /// Searches available listings. Matches the medicine name, any active ingredient or the equipment type.
    /// Medicine listings with fewer than two photos are hidden (FR-009).
    /// </summary>
    /// <param name="query">Part of a medicine, ingredient or equipment name.</param>
    /// <param name="categoryId">Only medicines of this category.</param>
    /// <param name="listingType">Medicine or Equipment.</param>
    /// <param name="lat">Caller's latitude. Send together with lng to get distances.</param>
    /// <param name="lng">Caller's longitude. Send together with lat.</param>
    /// <param name="radiusKm">Only listings within this many km (needs lat and lng, up to 500).</param>
    /// <param name="ct">Cancels the request when the client disconnects.</param>
    /// <param name="sort">Newest (default), Nearest (needs lat and lng) or ExpirySoonest.</param>
    /// <param name="page">Page number, starting at 1.</param>
    /// <param name="pageSize">Items per page (1 to 50).</param>
    /// <param name="equipmentTypeId">Only equipment of this type (for example wheelchairs).</param>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<PublicListingDto>>> Search(
        [FromQuery] string? query,
        [FromQuery] int? categoryId,
        [FromQuery] ListingType? listingType,
        [FromQuery] double? lat,
        [FromQuery] double? lng,
        [FromQuery] double? radiusKm,
        CancellationToken ct,
        [FromQuery] ListingSort sort = ListingSort.Newest,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] int? equipmentTypeId = null) =>
        Ok(await listings.SearchAsync(
            new SearchListingsRequest(query, categoryId, listingType, lat, lng, radiusKm, sort, page, pageSize, equipmentTypeId), ct));

    /// <summary>
    /// Uploads a photo for the caller's listing (JPEG, PNG or WebP, up to 5 MB, at most 5 photos).
    /// Medicine listings need at least two photos (FR-009).
    /// </summary>
    [HttpPost("{id:int}/images")]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<ListingDto>> AddImage(int id, [FromForm] UploadListingImageForm form, CancellationToken ct)
    {
        var error = ImageRules.Validate(form.File.ContentType, form.File.Length);
        if (error is not null)
        {
            return BadRequest(new ProblemDetails { Title = "Invalid image", Detail = error, Status = 400 });
        }

        await using var stream = form.File.OpenReadStream();
        var upload = new ImageUpload(stream, form.File.ContentType, form.File.Length);
        return Ok(await listings.AddImageAsync(CurrentUserId, id, upload, form.ImageType, ct));
    }

    /// <summary>Removes a photo from the caller's listing.</summary>
    [HttpDelete("{id:int}/images/{imageId:int}")]
    public async Task<IActionResult> RemoveImage(int id, int imageId, CancellationToken ct)
    {
        await listings.RemoveImageAsync(CurrentUserId, id, imageId, ct);
        return NoContent();
    }

    /// <summary>Multipart form for a listing photo.</summary>
    public class UploadListingImageForm
    {
        /// <summary>The image file.</summary>
        public IFormFile File { get; set; } = null!;

        /// <summary>Pack (the box) or ExpiryLabel (the expiry date).</summary>
        public ListingImageType ImageType { get; set; }
    }
}