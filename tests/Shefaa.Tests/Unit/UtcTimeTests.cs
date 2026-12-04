using Shefaa.Services.Common;
using Xunit;

namespace Shefaa.Tests.Unit;

/// <summary>Client times become UTC whatever kind they arrive with.</summary>
public class UtcTimeTests
{
    [Fact]
    public void AsUtc_HandlesEveryKind()
    {
        var utc = new DateTime(2026, 12, 5, 10, 0, 0, DateTimeKind.Utc);

        Assert.Equal(utc, utc.AsUtc());
        Assert.Equal(DateTimeKind.Utc, new DateTime(2026, 12, 5, 10, 0, 0).AsUtc().Kind);
        Assert.Equal(utc, utc.ToLocalTime().AsUtc());
    }

    [Fact]
    public void Today_IsTheUtcDate() =>
        Assert.Equal(new DateOnly(2026, 12, 4), new FixedTimeProvider(new DateTimeOffset(2026, 12, 4, 23, 30, 0, TimeSpan.Zero)).Today());
}
