namespace Shefaa.Core.Entities;

/// <summary>ENT-024 AuditLog: admin actions and status changes (FR-049, NFR-014).</summary>
public class AuditLog : IEntity
{
    public int Id { get; set; }

    /// <summary>Acting user (ApplicationUser.Id).</summary>
    public string UserId { get; set; } = string.Empty;

    public string Action { get; set; } = string.Empty;

    public string EntityType { get; set; } = string.Empty;

    public string EntityId { get; set; } = string.Empty;

    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}
