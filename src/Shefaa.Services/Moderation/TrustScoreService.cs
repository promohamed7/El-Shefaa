using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Shefaa.Core.Entities;
using Shefaa.Core.Enums;
using Shefaa.Core.Interfaces;
using Shefaa.Services.Common;

namespace Shefaa.Services.Moderation;

/// <summary>Recalculates and stores a user's trust score.</summary>
public interface ITrustScoreService
{
    Task RecalculateAsync(string userId, CancellationToken ct = default);
}

/// <inheritdoc />
public class TrustScoreService(IUnitOfWork uow, UserManager<ApplicationUser> users) : ITrustScoreService
{
    /// <inheritdoc />
    public async Task RecalculateAsync(string userId, CancellationToken ct = default)
    {
        var user = await users.FindByIdAsync(userId) ?? throw new NotFoundException("User not found.");

        var ratings = await uow.Repository<Review>().Query()
            .Where(r => r.RevieweeId == userId)
            .Select(r => r.Rating)
            .ToListAsync(ct);

        var upheld = await uow.Repository<Report>().Query()
            .CountAsync(r => r.TargetType == ReportTargetType.User
                          && r.TargetId == userId
                          && r.Status == ReportStatus.Upheld, ct);

        user.TrustScore = TrustScoreCalculator.Calculate(ratings, upheld);
        await users.UpdateAsync(user);
    }
}
