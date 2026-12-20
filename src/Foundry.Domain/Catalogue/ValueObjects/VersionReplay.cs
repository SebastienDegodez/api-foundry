using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The replay of a version a pull request proposes (FR-302, NFR-03): the verified examples of the version in force written as
/// examples of that version in a replay pull request of the owner team, then available on its mock once the importer of
/// Microcks imported them. One per version proposed (Q2): a new proposal of the version opens no other, it rewrites its pull
/// request while its examples are not imported.
/// </summary>
public sealed record VersionReplay(ReplayedProposal Proposal, ReplayProgress Progress)
{
    /// <summary>The replay of the version this comparison proposes, its pull request opened so, writing these examples, none imported yet.</summary>
    public static VersionReplay Opened(VersionComparison comparison, ReplayOpening opening, ReplaySelection selection) =>
        new(ReplayedProposal.Of(comparison), ReplayProgress.Opened(opening, selection));

    /// <summary>The version it replays.</summary>
    public ApiIdentity Replayed => Proposal.Version;

    public ReplayOpening Opening => Progress.Opening;

    public ReplaySelection Selection => Progress.Selection;

    /// <summary>Since when its examples are available on the mock of the version replayed; none while they are not.</summary>
    public DateTimeOffset? ImportedAt => Progress.ImportedAt;

    /// <summary>Whether its examples are available on the mock of the version replayed.</summary>
    public bool IsImported() => Progress.IsImported();

    /// <summary>The last replay test the team's CI launched against the mock of the version replayed; none while none was read (EP-003-S05).</summary>
    public ReplayTest? Test => Progress.Test;

    /// <summary>The same replay, the last replay test read being <paramref name="test"/>.</summary>
    public VersionReplay TestedBy(ReplayTest test) => this with { Progress = Progress.TestedBy(test) };

    /// <summary>Whether it is the replay of the version this comparison proposes.</summary>
    public bool IsOf(VersionComparison comparison) => Proposal.IsOf(comparison);

    /// <summary>
    /// Whether this comparison proposes its version again with other shapes while its examples are not imported (Q2): then
    /// its pull request is rewritten.
    /// </summary>
    public bool IsBehind(VersionComparison comparison) => !IsImported() && Proposal.IsBehind(comparison);

    /// <summary>The same replay, its pull request rewritten for this comparison with these examples, none imported yet (Q2).</summary>
    public VersionReplay RewrittenFor(VersionComparison comparison, ReplaySelection selection) =>
        new(ReplayedProposal.Of(comparison), Progress.Rewritten(selection));

    /// <summary>
    /// The same replay once its import is checked against the examples Microcks holds for the version replayed,
    /// <paramref name="held"/>, as a pass at <paramref name="at"/> read them: imported since then when it holds every one of
    /// them; as it is otherwise, and once imported, never again dated (AC-03).
    /// </summary>
    public VersionReplay ImportCheckedAgainst(IEnumerable<ExampleOfOperation> held, DateTimeOffset at) =>
        this with { Progress = Progress.ImportCheckedAgainst(held, at) };
}
