using System.Collections;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The replays of the versions proposed the catalogue keeps, first-class collection (FR-302): one per version proposed, kept
/// as long as a comparison of that version is kept, by API then version.
/// </summary>
public sealed class VersionReplays : IEnumerable<VersionReplay>
{
    private readonly IReadOnlyList<VersionReplay> replays;

    private VersionReplays(IEnumerable<VersionReplay> replays)
    {
        this.replays = [.. replays.OrderBy(replay => replay.Replayed.DisplayName(), StringComparer.Ordinal)];
    }

    /// <summary>Before the first replay.</summary>
    public static VersionReplays None { get; } = new([]);

    /// <summary>These replays, as a pass kept them.</summary>
    public static VersionReplays Of(IEnumerable<VersionReplay> replays) => new(replays);

    /// <summary>The replay of the version this comparison proposes; none while none was opened.</summary>
    public VersionReplay? Of(VersionComparison comparison) => replays.FirstOrDefault(replay => replay.IsOf(comparison));

    /// <summary>These replays, this one in place of the replay of the same version.</summary>
    public VersionReplays With(VersionReplay replay) => new([.. replays.Where(kept => kept.Replayed != replay.Replayed), replay]);

    /// <summary>The replays whose version one of these comparisons still proposes: a comparison withdrawn withdraws its replay.</summary>
    public VersionReplays KeptFor(VersionComparisons comparisons) => new(replays.Where(replay => comparisons.Any(replay.IsOf)));

    /// <summary>Whether these replays hold the same replays as those: a pass that changed none of them has nothing to write.</summary>
    public bool HoldTheSame(VersionReplays other) => replays.SequenceEqual(other.replays);

    /// <summary>The replays whose examples are not available on the mock yet.</summary>
    public IEnumerable<VersionReplay> Waiting() => replays.Where(replay => !replay.IsImported());

    /// <summary>The version each replay replays.</summary>
    public IEnumerable<ApiIdentity> Versions() => replays.Select(replay => replay.Replayed);

    public IEnumerator<VersionReplay> GetEnumerator() => replays.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
