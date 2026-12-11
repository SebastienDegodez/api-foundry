namespace Foundry.UnitTest.TrafficCounts;

/// <summary>The clock of every replica and of the projector, set by the scenarios: never the clock of the machine.</summary>
internal sealed class CountingClock(DateTimeOffset now) : TimeProvider
{
    public DateTimeOffset Now { get; set; } = now;

    public override DateTimeOffset GetUtcNow() => Now;
}
