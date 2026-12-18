using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The replay of a version a pull request proposes (FR-302, NFR-03): the verified examples of the version in force written as
/// examples of that version in a replay pull request of the owner team, then available on its mock once the importer of
/// Microcks imported them. One per version proposed (Q2): a new commit of the proposing pull request opens no other.
/// </summary>
public sealed record VersionReplay(ApiIdentity Replayed, ReplayProgress Progress)
{
    /// <summary>The replay of this version, its pull request opened so, writing these examples, none imported yet.</summary>
    public static VersionReplay Opened(ApiIdentity replayed, ReplayOpening opening, ReplaySelection selection) =>
        new(replayed, new ReplayProgress(opening, new ReplayImport(selection, null)));

    public ReplayOpening Opening => Progress.Opening;

    public ReplaySelection Selection => Progress.Import.Selection;

    /// <summary>Since when its examples are available on the mock of the version replayed; none while they are not.</summary>
    public DateTimeOffset? ImportedAt => Progress.Import.ImportedAt;

    /// <summary>Whether its examples are available on the mock of the version replayed.</summary>
    public bool IsImported() => ImportedAt is not null;

    /// <summary>Whether it is the replay of the version this comparison proposes.</summary>
    public bool IsOf(VersionComparison comparison) => comparison.Replayed() == Replayed;

    /// <summary>
    /// The same replay once the examples Microcks holds for the version replayed are <paramref name="held"/>, as a pass at
    /// <paramref name="at"/> read them: imported since then when it holds every one of them; as it is otherwise, and once
    /// imported, never again dated (AC-03).
    /// </summary>
    public VersionReplay SeenIn(IEnumerable<ExampleOfOperation> held, DateTimeOffset at) =>
        IsImported() || !Selection.AllAmong(held)
            ? this
            : this with { Progress = Progress with { Import = Progress.Import with { ImportedAt = at } } };
}
