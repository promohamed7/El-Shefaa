using NSubstitute;
using Shefaa.Core.Interfaces;
using Shefaa.Services.Common;
using Shefaa.Services.Contracts;
using Shefaa.Services.Moderation;
using Xunit;

namespace Shefaa.Tests.Unit;

public class ReviewServiceTests
{
    private readonly ReviewService _sut = new(
        Substitute.For<IUnitOfWork>(),
        Substitute.For<ITrustScoreService>());

    [Fact]
    public async Task UserCannotRateThemselves()
    {
        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _sut.AddAsync("user-1", new ReviewRequest("user-1", 5)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    public async Task RatingOutsideOneToFive_IsRejected(int rating)
    {
        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _sut.AddAsync("user-1", new ReviewRequest("user-2", rating)));
    }
}
