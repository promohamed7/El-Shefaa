using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Shefaa.Services.Auth;
using Shefaa.Services.Contracts;

namespace Shefaa.API.Controllers;

/// <summary>Registration, email confirmation, sign-in, token refresh and password recovery (BE1-06).</summary>
[ApiController]
[Route("api/auth")]
public class AuthController(IAuthService auth, IConfiguration configuration) : ApiControllerBase
{
    private string BaseUrl =>
        configuration["App:BaseUrl"] ?? throw new InvalidOperationException("App:BaseUrl is not configured.");

    /// <summary>Creates a DonorSeeker account and sends a confirmation email.</summary>
    [HttpPost("register")]
    public async Task<IActionResult> Register(
        [FromBody] RegisterRequest request,
        [FromServices] IValidator<RegisterRequest> validator,
        CancellationToken ct)
    {
        var check = await validator.ValidateAsync(request, ct);
        if (!check.IsValid) return ValidationFailed(check);

        await auth.RegisterAsync(request, BaseUrl, ct);
        return Accepted(new { message = "Check your email to confirm your account." });
    }

    /// <summary>Confirms an email address using the token from the confirmation link.</summary>
    [HttpPost("confirm-email")]
    public async Task<IActionResult> ConfirmEmail(
        [FromBody] ConfirmEmailRequest request,
        [FromServices] IValidator<ConfirmEmailRequest> validator,
        CancellationToken ct)
    {
        var check = await validator.ValidateAsync(request, ct);
        if (!check.IsValid) return ValidationFailed(check);

        await auth.ConfirmEmailAsync(request, ct);
        return NoContent();
    }

    /// <summary>Signs in and returns an access token and a refresh token. Limited to 5 attempts per IP per 15 minutes.</summary>
    [HttpPost("login")]
    [EnableRateLimiting("auth")]
    public async Task<ActionResult<AuthResult>> Login(
        [FromBody] LoginRequest request,
        [FromServices] IValidator<LoginRequest> validator,
        CancellationToken ct)
    {
        var check = await validator.ValidateAsync(request, ct);
        if (!check.IsValid) return ValidationFailed(check);

        return Ok(await auth.LoginAsync(request, ct));
    }

    /// <summary>Exchanges a valid refresh token for a new token pair (the old refresh token is replaced).</summary>
    [HttpPost("refresh")]
    public async Task<ActionResult<AuthResult>> Refresh(
        [FromBody] RefreshRequest request,
        [FromServices] IValidator<RefreshRequest> validator,
        CancellationToken ct)
    {
        var check = await validator.ValidateAsync(request, ct);
        if (!check.IsValid) return ValidationFailed(check);

        return Ok(await auth.RefreshAsync(request, ct));
    }

    /// <summary>Starts password recovery. Always returns 202, so it does not reveal which emails exist.</summary>
    [EnableRateLimiting("auth")]
    [HttpPost("forgot-password")]
    public async Task<IActionResult> ForgotPassword(
        [FromBody] ForgotPasswordRequest request,
        [FromServices] IValidator<ForgotPasswordRequest> validator,
        CancellationToken ct)
    {
        var check = await validator.ValidateAsync(request, ct);
        if (!check.IsValid) return ValidationFailed(check);

        await auth.ForgotPasswordAsync(request, BaseUrl, ct);
        return Accepted();
    }

    /// <summary>Sets a new password using the reset token and ends existing sessions.</summary>
    [EnableRateLimiting("auth")]
    [HttpPost("reset-password")]
    public async Task<IActionResult> ResetPassword(
        [FromBody] ResetPasswordRequest request,
        [FromServices] IValidator<ResetPasswordRequest> validator,
        CancellationToken ct)
    {
        var check = await validator.ValidateAsync(request, ct);
        if (!check.IsValid) return ValidationFailed(check);

        await auth.ResetPasswordAsync(request, ct);
        return NoContent();
    }
}
