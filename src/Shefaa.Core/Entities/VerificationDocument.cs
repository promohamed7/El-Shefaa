using Shefaa.Core.Enums;

namespace Shefaa.Core.Entities;

/// <summary>ENT-006 VerificationDocument: uploaded license or pharmacy document awaiting admin review (FR-004).</summary>
public class VerificationDocument : IEntity
{
    public int Id { get; set; }

    /// <summary>Applicant (ApplicationUser.Id).</summary>
    public string UserId { get; set; } = string.Empty;

    /// <summary>Private blob reference (NFR-006).</summary>
    public string FileUrl { get; set; } = string.Empty;

    public VerificationStatus Status { get; set; } = VerificationStatus.Pending;

    /// <summary>Required when Status is Rejected.</summary>
    public string? RejectionReason { get; set; }

    public DateTime? ReviewedAt { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
