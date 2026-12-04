using Shefaa.Services.Listings.Geo;
using Xunit;

namespace Shefaa.Tests.Unit;

public class GeoMathTests
{
    [Fact]
    public void SamePoint_IsZeroKm()
    {
        Assert.Equal(0, GeoMath.DistanceKm(31.2, 29.9, 31.2, 29.9), 3);
    }

    [Fact]
    public void AlexandriaToCairo_IsAbout181Km()
    {
        var km = GeoMath.DistanceKm(31.2, 29.9, 30.0444, 31.2357);

        Assert.InRange(km, 178, 184);
    }

    [Fact]
    public void Distance_IsTheSameBothWays()
    {
        var there = GeoMath.DistanceKm(31.2, 29.9, 30.0444, 31.2357);
        var back = GeoMath.DistanceKm(30.0444, 31.2357, 31.2, 29.9);

        Assert.Equal(there, back, 6);
    }

    [Fact]
    public void BoundingBox_ContainsPointsInsideTheRadius()
    {
        var box = GeoMath.BoundingBox(31.2, 29.9, 10);

        // About 5 km north and 5 km east are inside a 10 km radius.
        Assert.InRange(31.2 + 0.045, box.MinLat, box.MaxLat);
        Assert.InRange(29.9 + 0.052, box.MinLng, box.MaxLng);
    }

    [Fact]
    public void BoundingBox_LeavesOutFarPoints()
    {
        var box = GeoMath.BoundingBox(31.2, 29.9, 10);

        Assert.True(31.2 + 0.5 > box.MaxLat);
        Assert.True(29.9 + 0.5 > box.MaxLng);
    }

    [Fact]
    public void BoundingBox_NearThePole_StaysFinite()
    {
        var box = GeoMath.BoundingBox(89.99999, 0, 10);

        Assert.False(double.IsNaN(box.MinLng) || double.IsInfinity(box.MaxLng));
    }
}