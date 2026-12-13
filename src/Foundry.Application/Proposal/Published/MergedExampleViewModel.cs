using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal.Published;

/// <summary>
/// Read model, published to the catalogue (FR-102, FR-104): one example a merged pull request delivered, by its last merged
/// delivery: which example of which API version, its technique and the status of its response (none when the journal does
/// not know it), the kinds of origin of its values (never a value: NFR-02), the person who reviewed it and when (none when
/// the team's rule accepted it; the date none for a line written before it was kept), and when its pull request merged.
/// </summary>
public sealed record MergedExampleViewModel(
    ApiIdentity Api,
    string Operation,
    string Example,
    string Technique,
    string? Status,
    ValueList<string> Origins,
    string? ReviewedBy,
    DateTimeOffset? ReviewedAt,
    DateTimeOffset MergedAt);
