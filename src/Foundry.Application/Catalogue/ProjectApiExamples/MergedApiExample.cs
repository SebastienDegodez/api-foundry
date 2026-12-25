using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// An example a merged pull request delivered, as the catalogue receives it (FR-102, FR-104): which example of which API
/// version, its technique, the status of its response when known, the kinds of origin of its values, who reviewed it and
/// when (none when the team's rule accepted it), and when its pull request merged; its last test in Microcks, none when no
/// test replayed it (EP-001-S13). Names, codes and dates only (NFR-02).
/// </summary>
public sealed record MergedApiExample(
    ApiIdentity Api,
    string Operation,
    string Example,
    string Technique,
    string? Status,
    IReadOnlyList<string> Origins,
    string? ReviewedBy,
    DateTimeOffset? ReviewedAt,
    DateTimeOffset MergedAt)
{
    /// <summary>Its last test in Microcks; none when no test replayed it (EP-001-S13).</summary>
    public ExampleReplay? Replay { get; init; }

    /// <summary>Whether no other merged pull request delivered it: false when it is not known.</summary>
    public bool DeliveredOnce { get; init; }
}
