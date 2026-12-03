using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shefaa.Services.Consultations;
using Shefaa.Services.Contracts;

namespace Shefaa.API.Controllers;

/// <summary>Doctor availability slots and booked consultation sessions (BE3-04). Times are UTC.</summary>
[ApiController]
[Authorize]
public class SessionsController(ISessionService sessions) : ApiControllerBase
{
    /// <summary>A verified doctor offers a slot (15 to 120 minutes, in the future, up to 60 days ahead, not overlapping).</summary>
    [HttpPost("api/doctor/slots")]
    public async Task<ActionResult<SlotDto>> CreateSlot(
        [FromBody] CreateSlotRequest request,
        [FromServices] IValidator<CreateSlotRequest> validator,
        CancellationToken ct)
    {
        var check = await validator.ValidateAsync(request, ct);
        if (!check.IsValid) return ValidationFailed(check);

        var slot = await sessions.CreateSlotAsync(CurrentUserId, request, ct);
        return Created("api/doctor/slots", slot);
    }

    /// <summary>The calling doctor's slots from <paramref name="from"/> (default: now), earliest first, with the booked session id.</summary>
    /// <param name="from">Only slots that end after this time (UTC).</param>
    /// <param name="ct">Cancels the request when the client disconnects.</param>
    [HttpGet("api/doctor/slots")]
    public async Task<ActionResult<IReadOnlyList<SlotDto>>> MySlots([FromQuery] DateTime? from, CancellationToken ct) =>
        Ok(await sessions.ListMySlotsAsync(CurrentUserId, from, ct));

    /// <summary>Removes one of the calling doctor's free slots. Returns 409 when it is booked.</summary>
    [HttpDelete("api/doctor/slots/{id:int}")]
    public async Task<IActionResult> DeleteSlot(int id, CancellationToken ct)
    {
        await sessions.DeleteSlotAsync(CurrentUserId, id, ct);
        return NoContent();
    }

    /// <summary>Free future slots of verified doctors, earliest first (at most 200).</summary>
    /// <param name="doctorId">Only this doctor's slots.</param>
    /// <param name="specialty">Only doctors of this specialty.</param>
    /// <param name="ct">Cancels the request when the client disconnects.</param>
    [AllowAnonymous]
    [HttpGet("api/slots")]
    public async Task<ActionResult<IReadOnlyList<AvailableSlotDto>>> Available(
        [FromQuery] string? doctorId, [FromQuery] string? specialty, CancellationToken ct) =>
        Ok(await sessions.ListAvailableAsync(doctorId, specialty, ct));

    /// <summary>
    /// Books a free slot as a session with that doctor (<c>acceptDisclaimer</c> must be true). The doctor is notified.
    /// Returns 409 when the slot was just taken.
    /// </summary>
    [HttpPost("api/slots/{id:int}/book")]
    public async Task<ActionResult<BookSessionResult>> Book(
        int id,
        [FromBody] BookSessionRequest request,
        [FromServices] IValidator<BookSessionRequest> validator,
        CancellationToken ct)
    {
        var check = await validator.ValidateAsync(request, ct);
        if (!check.IsValid) return ValidationFailed(check);

        var result = await sessions.BookAsync(CurrentUserId, id, request, ct);
        return Created($"api/consultations/mine/{result.ConsultationId}", result);
    }

    /// <summary>The patient or the doctor cancels a booked session before it starts. The slot is freed and the other side is notified.</summary>
    [HttpPut("api/sessions/{consultationId:int}/cancel")]
    public async Task<IActionResult> Cancel(int consultationId, CancellationToken ct)
    {
        await sessions.CancelAsync(CurrentUserId, consultationId, ct);
        return NoContent();
    }

    /// <summary>
    /// The doctor completes a booked session with a summary for the patient (up to 4000 characters). The session chat
    /// becomes read-only and the patient is notified.
    /// </summary>
    [HttpPut("api/doctor/consultations/{consultationId:int}/complete")]
    public async Task<IActionResult> Complete(int consultationId, [FromBody] CompleteSessionRequest request, CancellationToken ct)
    {
        await sessions.CompleteAsync(CurrentUserId, consultationId, request.Summary, ct);
        return NoContent();
    }
}
