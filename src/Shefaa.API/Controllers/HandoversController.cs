using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shefaa.Services.Contracts;
using Shefaa.Services.Handovers;

namespace Shefaa.API.Controllers;

/// <summary>Handover confirmation with the 4-digit code and partner pharmacy verification (BE2-12, FR-027, FR-029).</summary>
[ApiController]
[Authorize]
public class HandoversController(IHandoverService handovers) : ApiControllerBase
{
    /// <summary>
    /// Completes the donation with the code the seeker shows. The donor enters it for in-person and pickup handovers;
    /// the partner pharmacy enters it for partner handovers, after it has received the medicine.
    /// Returns 400 for a wrong code, and 409 once five wrong codes have locked the handover.
    /// </summary>
    [HttpPost("api/requests/{id:int}/confirm-handover")]
    public async Task<IActionResult> Confirm(
        int id,
        [FromBody] ConfirmHandoverInput input,
        [FromServices] IValidator<ConfirmHandoverInput> validator,
        CancellationToken ct)
    {
        var check = await validator.ValidateAsync(input, ct);
        if (!check.IsValid) return ValidationFailed(check);

        await handovers.ConfirmAsync(CurrentUserId, id, input.Code, ct);
        return NoContent();
    }

    /// <summary>Reserved listings that go through the caller's partner pharmacy. Returns 403 for anyone who is not a verified pharmacy.</summary>
    [HttpGet("api/partner/handovers")]
    public async Task<ActionResult<IReadOnlyList<PartnerHandoverDto>>> ForPartner(CancellationToken ct) =>
        Ok(await handovers.ListForPartnerAsync(CurrentUserId, ct));

    /// <summary>
    /// The pharmacy received the medicine and checked it. The listing becomes AwaitingVerification and gets the
    /// Pharmacy Verified badge. Returns 409 unless the listing is Reserved.
    /// </summary>
    [HttpPut("api/partner/handovers/{listingId:int}/received")]
    public async Task<IActionResult> Received(int listingId, CancellationToken ct)
    {
        await handovers.PharmacyReceiveAsync(CurrentUserId, listingId, ct);
        return NoContent();
    }
}