using Microsoft.EntityFrameworkCore;
using Shefaa.Core.Entities;
using Shefaa.Core.Interfaces;
using Shefaa.Services.Common;
using Shefaa.Services.Contracts;

namespace Shefaa.Services.Moderation;

/// <summary>Rating of other users (BE1-13).</summary>
public interface IReviewService
{
    Task<Review> AddAsync(string reviewerId, ReviewRequest request, CancellationToken ct = default);
}

/// <inheritdoc />
public class ReviewService(IUnitOfWork uow, ITrustScoreService trust) : IReviewService
{
    /// <inheritdoc />
    public async Task<Review> AddAsync(string reviewerId, ReviewRequest request, CancellationToken ct = default)
    {
        if (reviewerId == request.RevieweeId)
        {
            throw new BusinessRuleException("You cannot rate yourself.");
        }

        if (request.Rating is < 1 or > 5)
        {
            throw new BusinessRuleException("Rating must be between 1 and 5.");
        }

        var repo = uow.Repository<Review>();

        // Assumption: one rating per reviewer and reviewee. Revisit when BE2/BE3 add listing and consultation context.
        var alreadyRated = await repo.Query()
            .AnyAsync(r => r.ReviewerId == reviewerId && r.RevieweeId == request.RevieweeId, ct);

        if (alreadyRated)
        {
            throw new ConflictException("You have already rated this user.");
        }

        var review = new Review
        {
            ReviewerId = reviewerId,
            RevieweeId = request.RevieweeId,
            Rating = request.Rating,
            CreatedAt = DateTime.UtcNow,
        };

        await repo.AddAsync(review, ct);
        await uow.SaveChangesAsync(ct);
        await trust.RecalculateAsync(request.RevieweeId, ct);
        return review;
    }
}
