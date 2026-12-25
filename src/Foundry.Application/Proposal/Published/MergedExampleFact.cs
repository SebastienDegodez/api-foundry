using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal.Published;

/// <summary>
/// Read model, published to the catalogue (FR-102, FR-104): one example a merged pull request delivered, by its last merged
/// delivery: which example of which API version, its technique and the status of its response (none when the journal does
/// not know it), the kinds of origin of its values (never a value: NFR-02), the person who reviewed it and when (none when
/// the team's rule accepted it; the date none for a line written before it was kept), and when its pull request merged. With
/// its last test in Microcks, as the last reading kept for the team space whose merged delivery wins holds it; none when no
/// test replayed it, when Microcks does not hold it, or holds only a later version without it (EP-001-S13).
/// </summary>
public sealed record MergedExampleFact(
    ApiIdentity Api,
    string Operation,
    string Example,
    string Technique,
    string? Status,
    ValueList<string> Origins,
    string? ReviewedBy,
    DateTimeOffset? ReviewedAt,
    DateTimeOffset MergedAt)
{
    /// <summary>Its last test in Microcks; none when no test replayed it (EP-001-S13).</summary>
    public LastTestFact? LastTest { get; init; }

    /// <summary>Whether no other merged pull request delivered it, whatever the team space: Microcks then holds no former one under its name.</summary>
    public bool DeliveredOnce { get; init; }
}
