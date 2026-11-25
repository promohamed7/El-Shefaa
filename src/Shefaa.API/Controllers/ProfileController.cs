using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shefaa.Core.Entities;
using Shefaa.Services.Contracts;
using Shefaa.Services.Profiles;

namespace Shefaa.API.Controllers;

/// <summary>The signed-in user's health profile and role profiles (BE1-10).</summary>
[ApiController]
[Authorize]
[Route("api/profile")]
public class ProfileController(IProfileService profiles) : ApiControllerBase
{
    /// <summary>Returns the caller's private health profile, creating an empty one on first use.</summary>
    [HttpGet("health")]
    public async Task<ActionResult<HealthProfile>> GetHealth(CancellationToken ct) =>
        Ok(await profiles.GetHealthProfileAsync(CurrentUserId, ct));

    /// <summary>Updates the caller's health profile.</summary>
    [HttpPut("health")]
    public async Task<ActionResult<HealthProfile>> UpdateHealth(
        [FromBody] UpdateHealthProfileRequest request,
        [FromServices] IValidator<UpdateHealthProfileRequest> validator,
        CancellationToken ct)
    {
        var check = await validator.ValidateAsync(request, ct);
        if (!check.IsValid) return ValidationFailed(check);

        return Ok(await profiles.UpdateHealthProfileAsync(CurrentUserId, request, ct));
    }

    /// <summary>Creates the caller's doctor profile. It stays unverified until an admin approves a document.</summary>
    [HttpPost("doctor")]
    public async Task<ActionResult<DoctorProfile>> CreateDoctor(
        [FromBody] DoctorProfileRequest request,
        [FromServices] IValidator<DoctorProfileRequest> validator,
        CancellationToken ct)
    {
        var check = await validator.ValidateAsync(request, ct);
        if (!check.IsValid) return ValidationFailed(check);

        return Created("api/profile/doctor", await profiles.CreateDoctorProfileAsync(CurrentUserId, request, ct));
    }

    /// <summary>Creates the caller's partner profile. It stays unverified until an admin approves a document.</summary>
    [HttpPost("partner")]
    public async Task<ActionResult<PartnerProfile>> CreatePartner(
        [FromBody] PartnerProfileRequest request,
        [FromServices] IValidator<PartnerProfileRequest> validator,
        CancellationToken ct)
    {
        var check = await validator.ValidateAsync(request, ct);
        if (!check.IsValid) return ValidationFailed(check);

        return Created("api/profile/partner", await profiles.CreatePartnerProfileAsync(CurrentUserId, request, ct));
    }
}
