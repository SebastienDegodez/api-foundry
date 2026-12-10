using Foundry.Application.Proposal;

namespace Foundry.Api.Proposals;

/// <summary>
/// The delivered examples journal of the team space (FR-104), the most recent opening first: per entry, which example of
/// which API, its technique and the kinds of origin of its values (never a value, NFR-02), who reviewed it (<c>null</c>
/// when the team's rule accepted it), when its pull request opened (ISO-8601, UTC), the pull request, its state
/// (<c>opened</c>, <c>merged</c>, <c>closed</c>) and whether the example counts as delivered.
/// </summary>
internal sealed record DeliveredExamplesView(IReadOnlyList<DeliveredExamplesView.DeliveredEntryView> Entries)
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
        bool Delivered);

    /// <summary>The pull request of an entry: its address and its number on the forge.</summary>
    internal sealed record DeliveredPullRequestView(string Address, string Number);

    public static DeliveredExamplesView Of(DeliveredExamplesViewModel journal) => new(
        [.. journal.Entries.Select(entry => new DeliveredEntryView(entry.Api, entry.Version, entry.Operation, entry.Example, entry.Technique,
            [.. entry.Origins], entry.ReviewedBy, DecisionHistoryView.InstantText(entry.OpenedAt),
            new DeliveredPullRequestView(entry.PullRequest.Address, entry.PullRequest.Number), entry.State, entry.Delivered))]);
}
