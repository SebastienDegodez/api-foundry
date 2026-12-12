namespace Foundry.Domain.Proposal;

/// <summary>One example a test of Microcks replayed, by its operation and its name, and how it ended (FR-104).</summary>
public sealed record ExampleReplay(ReviewItemKey Example, TestOutcome Outcome);
