using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Shefaa.Core.Entities;
using Shefaa.Core.Enums;
using Shefaa.Core.Interfaces;
using Shefaa.Services.Audit;
using Shefaa.Services.Common;

namespace Shefaa.Services.Admin;

/// <summary>Read-only user summary for the admin panel.</summary>
public record UserSummary(string Id, string? Email, string? FullName, AccountStatus Status, decimal TrustScore);

/// <summary>Admin user management: search and account standing (BE1-11).</summary>
public interface IAdminService
{
    Task<IReadOnlyList<UserSummary>> ListUsersAsync(string? search, CancellationToken ct = default);

    Task<UserSummary> GetUserAsync(string userId, CancellationToken ct = default);

    Task SetAccountStatusAsync(string adminId, string userId, AccountStatus status, CancellationToken ct = default);
}

/// <inheritdoc />
public class AdminService(
    IUnitOfWork uow,
    UserManager<ApplicationUser> users,
    IAuditService audit) : IAdminService
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<UserSummary>> ListUsersAsync(string? search, CancellationToken ct = default)
    {
        var query = users.Users;

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(u => (u.Email != null && u.Email.ToLower().Contains(term))
                                  || (u.FullName != null && u.FullName.ToLower().Contains(term)));
        }

        return await query
            .OrderBy(u => u.Email)
            .Take(100)
            .Select(u => new UserSummary(u.Id, u.Email, u.FullName, u.AccountStatus, u.TrustScore))
            .ToListAsync(ct);
    }

    /// <inheritdoc />
    public async Task<UserSummary> GetUserAsync(string userId, CancellationToken ct = default) =>
        await users.Users
            .Where(u => u.Id == userId)
            .Select(u => new UserSummary(u.Id, u.Email, u.FullName, u.AccountStatus, u.TrustScore))
            .FirstOrDefaultAsync(ct)
        ?? throw new NotFoundException("User not found.");

    /// <inheritdoc />
    public async Task SetAccountStatusAsync(string adminId, string userId, AccountStatus status, CancellationToken ct = default)
    {
        if (adminId == userId)
        {
            throw new BusinessRuleException("Admins cannot change their own account status.");
        }

        var user = await users.FindByIdAsync(userId) ?? throw new NotFoundException("User not found.");
        var previous = user.AccountStatus;
        user.AccountStatus = status;

        var result = await users.UpdateAsync(user);
        if (!result.Succeeded)
        {
            throw new BusinessRuleException(string.Join(" ", result.Errors.Select(e => e.Description)));
        }

        await audit.RecordAsync(adminId, $"AccountStatus:{previous}->{status}", nameof(ApplicationUser), userId, ct);
        await uow.SaveChangesAsync(ct);
    }
}
