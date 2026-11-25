using Shefaa.Services.Moderation;
using Xunit;

namespace Shefaa.Tests.Unit;

public class TrustScoreCalculatorTests
{
    [Fact]
    public void NoRatings_StartsAtNeutralScore()
    {
        Assert.Equal(50m, TrustScoreCalculator.Calculate([], 0));
    }

    [Fact]
    public void FiveStarRatings_GiveMaximumScore()
    {
        Assert.Equal(100m, TrustScoreCalculator.Calculate([5, 5], 0));
    }

    [Fact]
    public void UpheldReports_LowerTheScoreByTenEach()
    {
        Assert.Equal(80m, TrustScoreCalculator.Calculate([5], 2));
    }

    [Fact]
    public void Score_IsNeverBelowZero()
    {
        Assert.Equal(0m, TrustScoreCalculator.Calculate([1], 20));
    }
}
