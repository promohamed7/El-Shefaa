using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shefaa.Core.Constants;
using Shefaa.Core.Entities;
using Shefaa.Services.Admin;
using Shefaa.Services.Audit;
using Shefaa.Services.Contracts;
using Shefaa.Services.Moderation;
using Shefaa.Services.Verification;

namespace Shefaa.API.Controllers;

/// <summary>Admin panel endpoints: verification queue, user standing, moderation and audit (BE1-11, BE1-12).</summary>
[ApiController]
[Authorize(Roles = Roles.Admin)]
[Route("api/admin")]
public class AdminController(
    IAdminService admin,
    IVerificationService verification,
    IReportService reports,
    IAuditService audit) : ApiControllerBase
{
    /// <summary>Searches users by email or name (first 100 results).</summary>
    [HttpGet("users")]
    public async Task<ActionResult<IReadOnlyList<UserSummary>>> ListUsers([FromQuery] string? search, CancellationToken ct) =>
        Ok(await admin.ListUsersAsync(search, ct));

    /// <summary>One user's name, email and standing, so admin pages can show who is behind an id.</summary>
    [HttpGet("users/{userId}")]
    public async Task<ActionResult<UserSummary>> GetUser(string userId, CancellationToken ct) =>
        Ok(await admin.GetUserAsync(userId, ct));

    /// <summary>Sets a user's account standing (Active, Warned, Suspended or Blocked).</summary>
    [HttpPut("users/{userId}/status")]
    public async Task<IActionResult> SetUserStatus(
        string userId,
        [FromBody] AccountStatusRequest request,
        [FromServices] IValidator<AccountStatusRequest> validator,
        CancellationToken ct)
    {
        var check = await validator.ValidateAsync(request, ct);
        if (!check.IsValid) return ValidationFailed(check);

        await admin.SetAccountStatusAsync(CurrentUserId, userId, request.Status, ct);
        return NoContent();
    }

    /// <summary>Lists verification requests waiting for review.</summary>
    [HttpGet("verifications/pending")]
    public async Task<ActionResult<IReadOnlyList<VerificationDocument>>> PendingVerifications(CancellationToken ct) =>
        Ok(await verification.ListPendingAsync(ct));

    /// <summary>Approves or rejects a verification request. A rejection needs a reason.</summary>
    [HttpPost("verifications/{id:int}/decision")]
    public async Task<IActionResult> DecideVerification(
        int id,
        [FromBody] VerificationDecisionRequest request,
        [FromServices] IValidator<VerificationDecisionRequest> validator,
        CancellationToken ct)
    {
        var check = await validator.ValidateAsync(request, ct);
        if (!check.IsValid) return ValidationFailed(check);

        await verification.DecideAsync(CurrentUserId, id, request.Approve, request.RejectionReason, ct);
        return NoContent();
    }

    /// <summary>Lists open reports.</summary>
    [HttpGet("reports/open")]
    public async Task<ActionResult<IReadOnlyList<Report>>> OpenReports(CancellationToken ct) =>
        Ok(await reports.ListOpenAsync(ct));

    /// <summary>Upholds or dismisses a report.</summary>
    [HttpPost("reports/{id:int}/decision")]
    public async Task<IActionResult> DecideReport(
        int id,
        [FromBody] ReportDecisionRequest request,
        CancellationToken ct)
    {
        await reports.DecideAsync(CurrentUserId, id, request.Uphold, ct);
        return NoContent();
    }

    /// <summary>Returns the most recent audit entries.</summary>
    [HttpGet("audit-logs")]
    public async Task<ActionResult<IReadOnlyList<AuditLog>>> AuditLogs([FromQuery] int take = 100, CancellationToken ct = default) =>
        Ok(await audit.ListRecentAsync(Math.Clamp(take, 1, 500), ct));
}
