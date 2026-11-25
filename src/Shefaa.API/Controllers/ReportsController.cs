using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shefaa.Core.Entities;
using Shefaa.Services.Contracts;
using Shefaa.Services.Moderation;

namespace Shefaa.API.Controllers;

/// <summary>Reports on users or content (FR-006).</summary>
[ApiController]
[Authorize]
[Route("api/reports")]
public class ReportsController(IReportService reports) : ApiControllerBase
{
    /// <summary>Files a report. Admins review it through the admin panel.</summary>
    [HttpPost]
    public async Task<ActionResult<Report>> File(
        [FromBody] ReportRequest request,
        [FromServices] IValidator<ReportRequest> validator,
        CancellationToken ct)
    {
        var check = await validator.ValidateAsync(request, ct);
        if (!check.IsValid) return ValidationFailed(check);

        return Created("api/reports", await reports.FileAsync(CurrentUserId, request, ct));
    }
}
