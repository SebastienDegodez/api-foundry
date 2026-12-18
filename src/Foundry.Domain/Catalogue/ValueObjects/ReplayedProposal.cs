using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The version a replay replays (FR-302) and the shapes the comparison of that version compared when the replay last wrote
/// its examples (Q2): the version proposed again before its merge, with another shape, leaves the replay behind.
/// </summary>
public sealed record ReplayedProposal(ApiIdentity Version, ComparisonPrint Print)
{
    /// <summary>The version this comparison proposes, as it compared it.</summary>
    public static ReplayedProposal Of(VersionComparison comparison) => new(comparison.Replayed(), comparison.Print());

    /// <summary>Whether this comparison proposes the same version.</summary>
    public bool IsOf(VersionComparison comparison) => comparison.Replayed() == Version;

    /// <summary>Whether this comparison compared other shapes: a new proposal of the version, its examples to write again.</summary>
    public bool IsBehind(VersionComparison comparison) => !comparison.HasCompared(Print);
}
