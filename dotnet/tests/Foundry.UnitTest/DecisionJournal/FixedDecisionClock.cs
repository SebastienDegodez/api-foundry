using Foundry.Application.Proposal;

namespace Foundry.UnitTest.DecisionJournal;

/// <summary>The clock of the acceptance tests (fake by policy): the time a step sets. Port of FixedDecisionClock.java.</summary>
internal sealed class FixedDecisionClock : IDecisionClock
{
    private DateTimeOffset now = DateTimeOffset.Parse("2026-11-16T09:00:00Z", System.Globalization.CultureInfo.InvariantCulture);

    public void Set(DateTimeOffset time) => now = time;

    public DateTimeOffset Now() => now;
}
