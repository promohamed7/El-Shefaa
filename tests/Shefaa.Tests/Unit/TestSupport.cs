namespace Shefaa.Tests.Unit;

/// <summary>A clock that always says the same time, so date rules can be tested.</summary>
internal sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => now;
}