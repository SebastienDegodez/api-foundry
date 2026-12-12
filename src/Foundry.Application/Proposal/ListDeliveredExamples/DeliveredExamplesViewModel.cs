using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Read model: the delivered examples journal of a team space, the most recent opening first (FR-104), with the date of the
/// last reading of Microcks (none before the first one) and whether it is stale, beyond the staleness threshold of the
/// instance (NFR-03).
/// </summary>
public sealed record DeliveredExamplesViewModel(ValueList<DeliveredExampleEntry> Entries, DateTimeOffset? MicrocksReadAt, bool Stale);

/// <summary>
/// Read model: one entry of the journal: which example of which API, how it was made (its technique and the kinds of
/// origin of its values, never a value: NFR-02), who reviewed it (none when the team's rule accepted it), the pull request
/// that delivers it, when it opened and where it stands, whether the example counts as delivered, and what the last
/// reading of Microcks held of it (none before the first reading).
/// </summary>
public sealed record DeliveredExampleEntry(
    string Api,
    string Version,
    string Operation,
    string Example,
    string Technique,
    ValueList<string> Origins,
    string? ReviewedBy,
    DateTimeOffset OpenedAt,
    DeliveredPullRequest PullRequest,
    string State,
    bool Delivered,
    ExampleInMicrocksViewModel? Microcks);

/// <summary>Read model: the pull request of an entry, its address and its number on the forge.</summary>
public sealed record DeliveredPullRequest(string Address, string Number);

/// <summary>
/// Read model: what Microcks held of an example: <c>not-imported</c>, <c>imported</c> or <c>not-yet-in-later-version</c>;
/// its last test, when imported and replayed; the later version of its API that does not hold it yet.
/// </summary>
public sealed record ExampleInMicrocksViewModel(string Import, LastTestViewModel? LastTest, string? LaterVersion);

/// <summary>Read model: the last test of an example: <c>passed</c> or <c>failed</c>, and when it was launched.</summary>
public sealed record LastTestViewModel(string Outcome, DateTimeOffset At);
