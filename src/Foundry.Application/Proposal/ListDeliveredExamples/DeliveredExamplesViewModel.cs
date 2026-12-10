using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>Read model: the delivered examples journal of a team space, the most recent opening first (FR-104).</summary>
public sealed record DeliveredExamplesViewModel(ValueList<DeliveredExampleEntry> Entries);

/// <summary>
/// Read model: one entry of the journal: which example of which API, how it was made (its technique and the kinds of
/// origin of its values, never a value: NFR-02), who reviewed it (none when the team's rule accepted it), the pull request
/// that delivers it, when it opened and where it stands, and whether the example counts as delivered.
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
    bool Delivered);

/// <summary>Read model: the pull request of an entry, its address and its number on the forge.</summary>
public sealed record DeliveredPullRequest(string Address, string Number);
