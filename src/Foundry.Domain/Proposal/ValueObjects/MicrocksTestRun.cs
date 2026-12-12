using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>
/// A finished test of one API version in Microcks (FR-104): when it was launched, by the team's CI or by hand alike, and the
/// examples it replayed. Foundry never launches one: it only reads them.
/// </summary>
public sealed record MicrocksTestRun(DateTimeOffset At, ValueList<ExampleReplay> Replays);
