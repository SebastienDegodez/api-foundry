using Foundry.Api.Shared;
using Foundry.Application.Proposal;

namespace Foundry.Api.Proposals;

/// <summary>
/// The delivered examples journal of the team space (FR-104), the most recent opening first: per entry, which example of
/// which API, its technique and the kinds of origin of its values (never a value, NFR-02), who reviewed it (<c>null</c>
/// when the team's rule accepted it), when its pull request opened (ISO-8601, UTC), the pull request, its state
/// (<c>opened</c>, <c>merged</c>, <c>closed</c>), whether the example counts as delivered, and what the last reading of
/// Microcks held of it (<c>null</c> before the first reading); with the date of that reading (<c>null</c> before the
/// first one) and whether it is stale (NFR-03).
/// </summary>
internal sealed record DeliveredExamplesView(IReadOnlyList<DeliveredExamplesView.DeliveredEntryView> Entries, string? MicrocksReadAt, bool Stale, PageView Page)
{
    internal sealed record DeliveredEntryView(
        string Api,
        string Version,
        string Operation,
        string Example,
        string Technique,
        IReadOnlyList<string> Origins,
        string? ReviewedBy,
        string OpenedAt,
        DeliveredPullRequestView PullRequest,
        string State,
        bool Delivered,
        ExampleInMicrocksView? Microcks);

    /// <summary>The pull request of an entry: its address and its number on the forge.</summary>
    internal sealed record DeliveredPullRequestView(string Address, string Number);

    /// <summary>
    /// What Microcks held of an example: <c>not-imported</c>, <c>imported</c> or <c>not-yet-in-later-version</c>; its last
    /// test (<c>passed</c> or <c>failed</c>, launched at, ISO-8601, UTC) or <c>null</c>; the later version that does not hold
    /// it yet, or <c>null</c>.
    /// </summary>
    internal sealed record ExampleInMicrocksView(string Import, LastTestView? LastTest, string? LaterVersion);

    /// <summary>The last test of an example: its outcome and when it was launched.</summary>
    internal sealed record LastTestView(string Outcome, string At);

    public static DeliveredExamplesView Of(DeliveredExamplesViewModel journal, Paging paging)
    {
        var (rows, page) = paging.Cut(journal.Entries);
        return new([.. rows.Select(entry => new DeliveredEntryView(entry.Api, entry.Version, entry.Operation, entry.Example, entry.Technique,
            [.. entry.Origins], entry.ReviewedBy, DecisionHistoryView.InstantText(entry.OpenedAt),
            new DeliveredPullRequestView(entry.PullRequest.Address, entry.PullRequest.Number), entry.State, entry.Delivered, MicrocksOf(entry.Microcks)))],
        journal.MicrocksReadAt is { } readAt ? DecisionHistoryView.InstantText(readAt) : null, journal.Stale, page);
    }

    private static ExampleInMicrocksView? MicrocksOf(ExampleInMicrocksViewModel? microcks) => microcks is null
        ? null
        : new ExampleInMicrocksView(microcks.Import,
            microcks.LastTest is { } test ? new LastTestView(test.Outcome, DecisionHistoryView.InstantText(test.At)) : null, microcks.LaterVersion);
}
