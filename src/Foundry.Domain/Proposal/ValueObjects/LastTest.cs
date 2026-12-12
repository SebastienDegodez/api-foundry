namespace Foundry.Domain.Proposal;

/// <summary>The last test of Microcks that replayed an example (FR-104, NFR-03): how it ended, and when it was launched.</summary>
public sealed record LastTest(TestOutcome Outcome, DateTimeOffset At);
