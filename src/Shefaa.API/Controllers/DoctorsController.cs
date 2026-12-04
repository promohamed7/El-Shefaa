using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shefaa.Core.Enums;
using Shefaa.Services.Consultations;
using Shefaa.Services.Contracts;

namespace Shefaa.API.Controllers;

/// <summary>
/// The doctor dashboard (question queue, answers, own consultations) and public doctor profiles (BE3-03).
/// Doctor actions need a verified doctor profile; the service checks it, so a doctor does not have to sign in again
/// after an admin approves them.
/// </summary>
[ApiController]
[Authorize]
public class DoctorsController(IDoctorService doctors) : ApiControllerBase
{
    /// <summary>Verified doctors, optionally of one specialty, best rated first.</summary>
    /// <param name="specialty">Only this specialty.</param>
    /// <param name="ct">Cancels the request when the client disconnects.</param>
    [AllowAnonymous]
    [HttpGet("api/doctors")]
    public async Task<ActionResult<IReadOnlyList<DoctorProfileDto>>> List([FromQuery] string? specialty, CancellationToken ct) =>
        Ok(await doctors.ListDoctorsAsync(specialty, ct));

    /// <summary>A doctor's public profile: specialty, experience, average rating and answered consultations.</summary>
    [AllowAnonymous]
    [HttpGet("api/doctors/{userId}")]
    public async Task<ActionResult<DoctorProfileDto>> Profile(string userId, CancellationToken ct) =>
        Ok(await doctors.GetProfileAsync(userId, ct));

    /// <summary>
    /// The calling doctor's queue: open questions of their specialty that nobody took yet, emergencies first, then
    /// oldest first. Returns 403 for users without a verified doctor profile.
    /// </summary>
    /// <param name="ct">Cancels the request when the client disconnects.</param>
    /// <param name="page">Page number, starting at 1.</param>
    /// <param name="pageSize">Items per page (1 to 50).</param>
    [HttpGet("api/doctor/queue")]
    public async Task<ActionResult<IReadOnlyList<DoctorQueueItemDto>>> Queue(
        CancellationToken ct, [FromQuery] int page = 1, [FromQuery] int pageSize = 20) =>
        Ok(await doctors.GetQueueAsync(CurrentUserId, page, pageSize, ct));

    /// <summary>Consultations the calling doctor is in charge of, newest first.</summary>
    /// <param name="status">Answered, Closed, Booked, Completed or Cancelled.</param>
    /// <param name="ct">Cancels the request when the client disconnects.</param>
    [HttpGet("api/doctor/consultations")]
    public async Task<ActionResult<IReadOnlyList<DoctorConsultationDto>>> Mine([FromQuery] ConsultationStatus? status, CancellationToken ct) =>
        Ok(await doctors.ListMineAsync(CurrentUserId, status, ct));

    /// <summary>A consultation in the doctor's queue or charge, with files and answers. 404 otherwise.</summary>
    [HttpGet("api/doctor/consultations/{id:int}")]
    public async Task<ActionResult<DoctorConsultationDto>> Get(int id, CancellationToken ct) =>
        Ok(await doctors.GetAsync(CurrentUserId, id, ct));

    /// <summary>
    /// Answers a question (up to 4000 characters). The first answer puts the doctor in charge; follow-ups come from
    /// the same doctor only (409 for others). The patient is notified.
    /// </summary>
    [HttpPost("api/doctor/consultations/{id:int}/answers")]
    public async Task<ActionResult<AnswerDto>> Answer(int id, [FromBody] AnswerRequest request, CancellationToken ct)
    {
        var answer = await doctors.AnswerAsync(CurrentUserId, id, request.Content, ct);
        return Created($"api/doctor/consultations/{id}", answer);
    }

    /// <summary>The patient's health profile, when they shared it on this consultation and the caller is the doctor in charge. 404 otherwise.</summary>
    [HttpGet("api/doctor/consultations/{id:int}/health-profile")]
    public async Task<ActionResult<SharedHealthProfileDto>> HealthProfile(int id, CancellationToken ct) =>
        Ok(await doctors.GetSharedHealthProfileAsync(CurrentUserId, id, ct));
}
