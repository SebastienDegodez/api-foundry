namespace Foundry.Application.Proposal.Published;

/// <summary>
/// Read model, published to the catalogue (FR-104, EP-001-S13): the last test of Microcks that replayed a delivered example,
/// how it ended (<c>passed</c>, <c>failed</c>) and when it was launched.
/// </summary>
public sealed record LastTestFact(string Outcome, DateTimeOffset At);
