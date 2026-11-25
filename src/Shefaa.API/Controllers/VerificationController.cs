using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shefaa.Core.Entities;
using Shefaa.Services.Contracts;
using Shefaa.Services.Verification;

namespace Shefaa.API.Controllers;

/// <summary>Doctor and partner document submission (BE1-09).</summary>
[ApiController]
[Authorize]
[Route("api/verification")]
public class VerificationController(IVerificationService verification) : ApiControllerBase
{
    /// <summary>Submits a license or pharmacy document for admin review.</summary>
    [HttpPost]
    public async Task<ActionResult<VerificationDocument>> Submit(
        [FromBody] SubmitVerificationRequest request,
        [FromServices] IValidator<SubmitVerificationRequest> validator,
        CancellationToken ct)
    {
        var check = await validator.ValidateAsync(request, ct);
        if (!check.IsValid) return ValidationFailed(check);

        var document = await verification.SubmitAsync(CurrentUserId, request.FileUrl, ct);
        return Accepted(document);
    }
}
