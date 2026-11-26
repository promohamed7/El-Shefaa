using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Shefaa.Services.Auth;
using Shefaa.Services.Contracts;

namespace Shefaa.API.Controllers;

/// <summary>Phone verification by SMS code (BE1-14). The user must be signed in.</summary>
[ApiController]
[Route("api/otp")]
[Authorize]
public class OtpController(IOtpService otp) : ApiControllerBase
{
    /// <summary>Sends a 6-digit verification code by SMS to the given phone number. Limited by the auth rate limit.</summary>
    [HttpPost("send")]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> Send(
        [FromBody] OtpSendRequest request,
        [FromServices] IValidator<OtpSendRequest> validator,
        CancellationToken ct)
    {
        var check = await validator.ValidateAsync(request, ct);
        if (!check.IsValid) return ValidationFailed(check);

        await otp.SendCodeAsync(CurrentUserId, request.PhoneNumber, ct);
        return Accepted(new { message = "Verification code sent." });
    }

    /// <summary>Confirms the phone number with the code. Limited by the auth rate limit.</summary>
    [HttpPost("verify")]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> Verify(
        [FromBody] OtpVerifyRequest request,
        [FromServices] IValidator<OtpVerifyRequest> validator,
        CancellationToken ct)
    {
        var check = await validator.ValidateAsync(request, ct);
        if (!check.IsValid) return ValidationFailed(check);

        await otp.VerifyCodeAsync(CurrentUserId, request.PhoneNumber, request.Code, ct);
        return NoContent();
    }
}
