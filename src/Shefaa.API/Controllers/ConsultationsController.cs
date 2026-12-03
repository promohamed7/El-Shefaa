using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shefaa.Core.Constants;
using Shefaa.Core.Enums;
using Shefaa.Services.Common;
using Shefaa.Services.Consultations;
using Shefaa.Services.Contracts;

namespace Shefaa.API.Controllers;

/// <summary>Free medical questions: disclaimer, asking, attachments and the patient's own questions (BE3-01).</summary>
[ApiController]
[Authorize]
[Route("api/consultations")]
public class ConsultationsController(IConsultationService consultations) : ApiControllerBase
{
    /// <summary>The medical disclaimer the patient must accept, and the ambulance number.</summary>
    [AllowAnonymous]
    [HttpGet("disclaimer")]
    public ActionResult<DisclaimerDto> Disclaimer() => Ok(consultations.GetDisclaimer());

    /// <summary>The specialties a question can be sent to.</summary>
    [AllowAnonymous]
    [HttpGet("specialties")]
    public ActionResult<IReadOnlyList<string>> SpecialtyList() => Ok(Specialties.All);

    /// <summary>
    /// Asks a question. <c>acceptDisclaimer</c> must be true. When the text contains emergency warning signs, the
    /// question is still saved, but the response has <c>isEmergency = true</c> and a message to call the ambulance (123)
    /// that the app must show first.
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<CreateConsultationResult>> Create(
        [FromBody] CreateConsultationRequest request,
        [FromServices] IValidator<CreateConsultationRequest> validator,
        CancellationToken ct)
    {
        var check = await validator.ValidateAsync(request, ct);
        if (!check.IsValid) return ValidationFailed(check);

        var result = await consultations.CreateAsync(CurrentUserId, request, ct);
        return Created($"api/consultations/{result.Consultation.Id}", result);
    }

    /// <summary>The caller's questions and sessions, newest first.</summary>
    /// <param name="status">Open, Answered, Closed, Booked, Completed or Cancelled.</param>
    /// <param name="ct">Cancels the request when the client disconnects.</param>
    [HttpGet("mine")]
    public async Task<ActionResult<IReadOnlyList<ConsultationDto>>> Mine([FromQuery] ConsultationStatus? status, CancellationToken ct) =>
        Ok(await consultations.ListMineAsync(CurrentUserId, status, ct));

    /// <summary>One of the caller's consultations. Returns 404 for anyone else's.</summary>
    [HttpGet("mine/{id:int}")]
    public async Task<ActionResult<ConsultationDto>> GetMine(int id, CancellationToken ct) =>
        Ok(await consultations.GetMineAsync(CurrentUserId, id, ct));

    /// <summary>Closes one of the caller's questions. Returns 409 when it is already closed.</summary>
    [HttpPut("{id:int}/close")]
    public async Task<IActionResult> Close(int id, CancellationToken ct)
    {
        await consultations.CloseAsync(CurrentUserId, id, ct);
        return NoContent();
    }

    /// <summary>
    /// Adds a private file (JPEG, PNG, WebP or PDF, up to 10 MB, at most 5) to one of the caller's open consultations.
    /// Files are never public: they are downloaded through the attachment endpoint with the access token.
    /// </summary>
    [HttpPost("{id:int}/attachments")]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<AttachmentDto>> AddAttachment(int id, IFormFile file, CancellationToken ct)
    {
        var error = AttachmentRules.Validate(file.ContentType, file.Length);
        if (error is not null) throw new BusinessRuleException(error);

        await using var stream = file.OpenReadStream();
        var attachment = await consultations.AddAttachmentAsync(
            CurrentUserId, id, new AttachmentUpload(stream, file.ContentType, file.Length), ct);
        return Created(attachment.Url, attachment);
    }

    /// <summary>
    /// Rates the doctor who answered or held one of the caller's consultations (1–5, once per consultation).
    /// The doctor's trust score and profile rating are updated.
    /// </summary>
    [HttpPost("{id:int}/rating")]
    public async Task<IActionResult> Rate(int id, [FromBody] RateDoctorRequest request, CancellationToken ct)
    {
        await consultations.RateDoctorAsync(CurrentUserId, id, request.Rating, ct);
        return NoContent();
    }

    /// <summary>
    /// Lets the doctor in charge read the caller's health profile for this consultation only, or stops it.
    /// Sharing is off by default.
    /// </summary>
    [HttpPut("{id:int}/health-profile-sharing")]
    public async Task<IActionResult> ShareHealthProfile(int id, [FromBody] ShareHealthProfileRequest request, CancellationToken ct)
    {
        await consultations.SetHealthProfileSharingAsync(CurrentUserId, id, request.Share, ct);
        return NoContent();
    }

    /// <summary>Downloads an attachment. Only the patient and the doctors who may see the consultation get it; anyone else gets 404.</summary>
    [HttpGet("{id:int}/attachments/{attachmentId:int}")]
    public async Task<IActionResult> Attachment(int id, int attachmentId, CancellationToken ct)
    {
        var file = await consultations.OpenAttachmentAsync(CurrentUserId, id, attachmentId, ct);
        return File(file.Content, file.ContentType);
    }
}
