namespace Shefaa.Services.Listings.Geo;

/// <summary>Distance helpers for listings stored as latitude/longitude (BE2-05).</summary>
public static class GeoMath
{
    private const double EarthRadiusKm = 6371.0088;
    private const double KmPerDegree = 111.32;

    /// <summary>Great-circle distance in kilometres (Haversine formula).</summary>
    public static double DistanceKm(double lat1, double lng1, double lat2, double lng2)
    {
        var dLat = ToRadians(lat2 - lat1);
        var dLng = ToRadians(lng2 - lng1);
        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Cos(ToRadians(lat1)) * Math.Cos(ToRadians(lat2)) * Math.Sin(dLng / 2) * Math.Sin(dLng / 2);
        return EarthRadiusKm * 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
    }

    /// <summary>
    /// A rectangle that contains every point within <paramref name="radiusKm"/>. Search (BE2-06) filters by this
    /// rectangle in SQL first, then keeps only the points whose real distance is inside the radius.
    /// </summary>
    public static (double MinLat, double MaxLat, double MinLng, double MaxLng) BoundingBox(double lat, double lng, double radiusKm)
    {
        var latDelta = radiusKm / KmPerDegree;
        var lngDelta = radiusKm / (KmPerDegree * Math.Max(Math.Cos(ToRadians(lat)), 0.0001));
        return (lat - latDelta, lat + latDelta, lng - lngDelta, lng + lngDelta);
    }

    private static double ToRadians(double degrees) => degrees * Math.PI / 180;
}