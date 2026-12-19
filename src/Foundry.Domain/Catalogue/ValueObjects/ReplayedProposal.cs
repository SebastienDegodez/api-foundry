using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The version a replay replays (FR-302) and what the comparison of that version compared when the replay last wrote its
/// examples (Q2): the version in force they come from, and the prints of the two shapes. The version proposed again before
/// its merge, with another shape, leaves the replay behind; once the version replayed is in force, its test is still named
/// after the version its examples came from (Q4).
/// </summary>
public sealed record ReplayedProposal(ApiIdentity Version, ComparisonBasis Basis)
{
    /// <summary>The version this comparison proposes, as it compared it.</summary>
    public static ReplayedProposal Of(VersionComparison comparison) => new(comparison.Replayed(), comparison.Outcome.Basis);

    /// <summary>The prints of the shapes it compared.</summary>
    public ComparisonPrint Print => Basis.Print;

    /// <summary>The version in force its examples come from, which names its replay test (Q4).</summary>
    public ApiVersion InForce => Basis.Versions.Current;

    /// <summary>
    /// The name of its replay test, <c>rejeu-2.3.0</c>; none while the version in force it comes from is unknown, compared
    /// with itself: kept before that version was, its comparison gone (Q4).
    /// </summary>
    public string? Test => InForce == Version.Version ? null : ReplayNames.TestOf(InForce);

    /// <summary>Whether this comparison proposes the same version.</summary>
    public bool IsOf(VersionComparison comparison) => comparison.Replayed() == Version;

    /// <summary>Whether this comparison compared other shapes: a new proposal of the version, its examples to write again.</summary>
    public bool IsBehind(VersionComparison comparison) => !comparison.HasCompared(Print);
}
