namespace Shefaa.Services.Common;

/// <summary>Date helpers on the injected clock, so every rule reads "today" the same way (UTC).</summary>
public static class TimeProviderExtensions
{
    /// <summary>Today's date in UTC.</summary>
    public static DateOnly Today(this TimeProvider time) => DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime);
}
