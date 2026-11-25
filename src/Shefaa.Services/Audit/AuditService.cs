using Microsoft.EntityFrameworkCore;
using Shefaa.Core.Entities;
using Shefaa.Core.Interfaces;

namespace Shefaa.Services.Audit;

/// <summary>Records admin actions and listing or status changes (BE1-12).</summary>
public interface IAuditService
{
    /// <summary>Stages an audit entry. The caller saves it with its own change.</summary>
    Task RecordAsync(string userId, string action, string entityType, string entityId, CancellationToken ct = default);

    Task<IReadOnlyList<AuditLog>> ListRecentAsync(int take = 100, CancellationToken ct = default);
}

/// <inheritdoc />
public class AuditService(IUnitOfWork uow) : IAuditService
{
    /// <inheritdoc />
    public async Task RecordAsync(string userId, string action, string entityType, string entityId, CancellationToken ct = default)
    {
        await uow.Repository<AuditLog>().AddAsync(new AuditLog
        {
            UserId = userId,
            Action = action,
            EntityType = entityType,
            EntityId = entityId,
            Timestamp = DateTime.UtcNow,
        }, ct);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<AuditLog>> ListRecentAsync(int take = 100, CancellationToken ct = default)
        => await uow.Repository<AuditLog>().Query()
            .OrderByDescending(a => a.Timestamp)
            .Take(take)
            .ToListAsync(ct);
}
