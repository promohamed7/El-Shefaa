using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Shefaa.Services.Contracts;
using Shefaa.Services.Triage;

namespace Shefaa.API.Controllers;

/// <summary>AI symptom checker that suggests a specialty before asking a question or booking a session (BE3-09).</summary>
[ApiController]
[Authorize]
[Route("api/triage")]
public class TriageController(ITriageService triage) : ApiControllerBase
{
    /// <summary>
    /// Runs one triage step. Send the symptoms and every follow-up answer so far (the endpoint keeps no state).
    /// The reply is either <c>followUpQuestion</c> (ask it, then call again with the answer appended) or a
    /// recommendation (<c>specialty</c>, <c>urgency</c>, <c>advice</c>). <c>isEmergency = true</c> means: show the
    /// ambulance message and stop. <c>source</c> is <c>ai</c> or <c>rules</c> (fallback). Limited to 30 calls per
    /// user every 10 minutes.
    /// </summary>
    [HttpPost]
    [EnableRateLimiting("triage")]
    public async Task<ActionResult<TriageResult>> Assess(
        [FromBody] TriageRequest request,
        [FromServices] IValidator<TriageRequest> validator,
        CancellationToken ct)
    {
        var check = await validator.ValidateAsync(request, ct);
        if (!check.IsValid) return ValidationFailed(check);

        return Ok(await triage.AssessAsync(request, ct));
    }
}
