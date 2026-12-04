using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shefaa.Core.Enums;
using Shefaa.Services.Contracts;
using Shefaa.Services.Requests;
using Shefaa.Services.Common;
using Shefaa.Services.Listings;
using Shefaa.Services.Notifications;

namespace Shefaa.API.Controllers;

/// <summary>Donation requests: seekers ask for listings, donors see who asked (BE2-08, FR-020, FR-023).</summary>
[ApiController]
[Authorize]
public class RequestsController(IRequestService requests, IDonationNotifications notify) : ApiControllerBase
{
    /// <summary>
    /// Requests a listing (multipart form). The listing must be Available or Requested and not the caller's own.
    /// Limits: at most 3 pending requests per user, and a few minutes between requests (returns 400).
    /// A prescription photo (JPEG, PNG or WebP, up to 5 MB) is required for prescription-only medicines.
    /// </summary>
    [HttpPost("api/listings/{listingId:int}/requests")]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<RequestDto>> Create(
        int listingId,
        [FromForm] CreateRequestForm form,
        [FromServices] IValidator<CreateRequestInput> validator,
        CancellationToken ct)
    {
        var input = new CreateRequestInput(form.Quantity, form.Message, form.DependentId);
        var check = await validator.ValidateAsync(input, ct);
        if (!check.IsValid) return ValidationFailed(check);

        ImageUpload? upload = null;
        Stream? stream = null;
        if (form.Prescription is not null)
        {
            var error = ImageRules.Validate(form.Prescription.ContentType, form.Prescription.Length);
            if (error is not null) throw new BusinessRuleException(error);

            stream = form.Prescription.OpenReadStream();
            upload = new ImageUpload(stream, form.Prescription.ContentType, form.Prescription.Length);
        }

        try
        {
            var created = await requests.CreateAsync(CurrentUserId, listingId, input, upload, ct);
            await notify.RequestCreatedAsync(created.Id, ct); // BE3-02: tell the donor
            return Created("api/requests/mine", created);
        }
        finally
        {
            if (stream is not null) await stream.DisposeAsync();
        }
    }

    /// <summary>The caller's own requests, newest first. Optionally filter by status.</summary>
    /// <param name="status">Pending, Accepted, Declined or Withdrawn.</param>
    /// <param name="ct">Cancels the request when the client disconnects.</param>
    [HttpGet("api/requests/mine")]
    public async Task<ActionResult<IReadOnlyList<RequestDto>>> Mine([FromQuery] RequestStatus? status, CancellationToken ct) =>
        Ok(await requests.ListMineAsync(CurrentUserId, status, ct));

    /// <summary>Withdraws a pending request. Returns 409 for any other state.</summary>
    [HttpPut("api/requests/{id:int}/withdraw")]
    public async Task<IActionResult> Withdraw(int id, CancellationToken ct)
    {
        await requests.WithdrawAsync(CurrentUserId, id, ct);
        return NoContent();
    }

    /// <summary>The requests on one of the caller's own listings. Returns 404 for a listing that is not theirs.</summary>
    [HttpGet("api/listings/{listingId:int}/requests")]
    public async Task<ActionResult<IReadOnlyList<IncomingRequestDto>>> ForListing(int listingId, CancellationToken ct) =>
        Ok(await requests.ListForListingAsync(CurrentUserId, listingId, ct));

    /// <summary>
    /// The prescription photo of a request. Only the seeker who sent it and the donor of the listing can open it;
    /// anyone else gets 404.
    /// </summary>
    [HttpGet("api/requests/{id:int}/prescription")]
    public async Task<IActionResult> Prescription(int id, CancellationToken ct)
    {
        var file = await requests.GetPrescriptionAsync(CurrentUserId, id, ct);
        return File(file.Content, file.ContentType);
    }

    /// <summary>
    /// The donor accepts a pending request on their own listing. The listing is reserved, the other pending
    /// requests are declined and a chat opens, all in one transaction. Returns 409 when it cannot be accepted.
    /// </summary>
    [HttpPut("api/requests/{id:int}/accept")]
    public async Task<ActionResult<AcceptedRequestDto>> Accept(int id, CancellationToken ct)
    {
        // BE3-02: remember who was waiting, so the seekers declined by this acceptance are told why.
        var pendingBefore = await notify.PendingOnSameListingAsync(id, ct);
        var accepted = await requests.AcceptAsync(CurrentUserId, id, ct);
        await notify.RequestAcceptedAsync(id, pendingBefore, ct);
        return Ok(accepted);
    }

    /// <summary>The donor declines a pending request on their own listing. Returns 409 when it is not pending.</summary>
    [HttpPut("api/requests/{id:int}/decline")]
    public async Task<IActionResult> Decline(int id, CancellationToken ct)
    {
        await requests.DeclineAsync(CurrentUserId, id, ct);
        await notify.RequestDeclinedAsync(id, ct); // BE3-02: tell the seeker
        return NoContent();
    }

    /// <summary>
    /// Handover details of an accepted request: the chat thread and the location the handover method reveals
    /// (Pickup: the donor's address; PartnerPharmacy: the pharmacy; InPerson: none, agree in chat).
    /// Only the seeker and the donor can read it.
    /// </summary>
    [HttpGet("api/requests/{id:int}/handover")]
    public async Task<ActionResult<HandoverInfoDto>> Handover(int id, CancellationToken ct) =>
        Ok(await requests.GetHandoverAsync(CurrentUserId, id, ct));
}

/// <summary>Multipart form for a donation request.</summary>
public class CreateRequestForm
{
    /// <summary>How many units are requested.</summary>
    public int Quantity { get; set; }

    /// <summary>Optional message to the donor (up to 1000 characters).</summary>
    public string? Message { get; set; }

    /// <summary>Set when requesting on behalf of one of the caller's dependents.</summary>
    public int? DependentId { get; set; }

    /// <summary>Prescription photo, required for prescription-only medicines.</summary>
    public IFormFile? Prescription { get; set; }
}