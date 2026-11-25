using Microsoft.EntityFrameworkCore;
using Shefaa.Core.Entities;
using Shefaa.Core.Enums;
using Shefaa.Core.Interfaces;
using Shefaa.Services.Audit;
using Shefaa.Services.Common;
using Shefaa.Services.Contracts;

namespace Shefaa.Services.Moderation;

/// <summary>Reports on users and content, and admin decisions on them (BE1-13).</summary>
public interface IReportService
{
    Task<Report> FileAsync(string reporterId, ReportRequest request, CancellationToken ct = default);

    Task<IReadOnlyList<Report>> ListOpenAsync(CancellationToken ct = default);

    Task DecideAsync(string adminId, int reportId, bool uphold, CancellationToken ct = default);
}

/// <inheritdoc />
public class ReportService(
    IUnitOfWork uow,
    IAuditService audit,
    ITrustScoreService trust) : IReportService
{
    /// <inheritdoc />
    public async Task<Report> FileAsync(string reporterId, ReportRequest request, CancellationToken ct = default)
    {
        if (request.TargetType == ReportTargetType.User && request.TargetId == reporterId)
        {
            throw new BusinessRuleException("You cannot report yourself.");
        }

        var repo = uow.Repository<Report>();
        var duplicate = await repo.Query().AnyAsync(r =>
            r.ReporterId == reporterId
            && r.TargetType == request.TargetType
            && r.TargetId == request.TargetId
            && r.Status == ReportStatus.Open, ct);

        if (duplicate)
        {
            throw new ConflictException("You already have an open report for this item.");
        }

        var report = new Report
        {
            ReporterId = reporterId,
            TargetType = request.TargetType,
            TargetId = request.TargetId,
            Reason = InputSanitizer.Clean(request.Reason) ?? string.Empty,
            Status = ReportStatus.Open,
            CreatedAt = DateTime.UtcNow,
        };

        await repo.AddAsync(report, ct);
        await uow.SaveChangesAsync(ct);
        return report;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Report>> ListOpenAsync(CancellationToken ct = default)
        => await uow.Repository<Report>().Query()
            .Where(r => r.Status == ReportStatus.Open)
            .OrderBy(r => r.CreatedAt)
            .ToListAsync(ct);

    /// <inheritdoc />
    public async Task DecideAsync(string adminId, int reportId, bool uphold, CancellationToken ct = default)
    {
        var report = await uow.Repository<Report>().GetByIdAsync(reportId, ct)
            ?? throw new NotFoundException("Report not found.");

        if (report.Status != ReportStatus.Open)
        {
            throw new ConflictException("This report was already decided.");
        }

        report.Status = uphold ? ReportStatus.Upheld : ReportStatus.Dismissed;
        await audit.RecordAsync(adminId, uphold ? "ReportUpheld" : "ReportDismissed", nameof(Report), reportId.ToString(), ct);
        await uow.SaveChangesAsync(ct);

        if (uphold && report.TargetType == ReportTargetType.User)
        {
            await trust.RecalculateAsync(report.TargetId, ct);
        }
    }
}
