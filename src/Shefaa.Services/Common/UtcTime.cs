namespace Shefaa.Services.Common;

/// <summary>UTC helpers: the API stores and returns UTC only; the frontend converts to local time.</summary>
public static class UtcTime
{
    /// <summary>Today's date in UTC on the injected clock, so every rule reads "today" the same way.</summary>
    public static DateOnly Today(this TimeProvider time) => DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime);

    /// <summary>
    /// A client-supplied time as UTC. "…Z" stays as is, "…+02:00" (read as server-local) is converted, and a time
    /// without an offset is taken as UTC.
    /// </summary>
    public static DateTime AsUtc(this DateTime value) => value.Kind switch
    {
        DateTimeKind.Local => value.ToUniversalTime(),
        DateTimeKind.Unspecified => DateTime.SpecifyKind(value, DateTimeKind.Utc),
        _ => value,
    };
}
