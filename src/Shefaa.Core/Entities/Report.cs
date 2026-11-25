using Shefaa.Core.Enums;

namespace Shefaa.Core.Entities;

/// <summary>ENT-022 Report: a report on a user or on content (FR-006, FR-045).</summary>
public class Report : IEntity
{
    public int Id { get; set; }

    public string ReporterId { get; set; } = string.Empty;

    public ReportTargetType TargetType { get; set; }

    /// <summary>Id of the reported item (string, because the target may be any entity type).</summary>
    public string TargetId { get; set; } = string.Empty;

    public string Reason { get; set; } = string.Empty;

    public ReportStatus Status { get; set; } = ReportStatus.Open;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
