using Foundry.Api.Shared;
using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;

namespace Foundry.Api.Proposals;

/// <summary>
/// The evolutions the agents of a team space proposed, the most recent first (FR-204): each with its API and the version the agent read, when it was proposed
/// (ISO-8601, UTC), the person and the agent, why, its state (<c>inReview</c>, <c>pullRequestOpened</c>, <c>rejected</c>) and its pull request once opened. A
/// rejection tells no reason: the team that owns the API keeps it (NFR-02).
/// </summary>
internal sealed record SentEvolutionListView(IReadOnlyList<SentEvolutionListView.SentEvolutionView> Evolutions)
{
    internal sealed record SentEvolutionView(
        string Id, string Api, string Version, string ProposedAt, string Person, string Agent, string Reason, EvolutionState State, string? PullRequest);

    public static SentEvolutionListView Of(IEnumerable<SentEvolutionViewModel> sent) => new([.. sent.Select(Of)]);

    private static SentEvolutionView Of(SentEvolutionViewModel evolution)
    {
        var ((id, (author, at), api, reason), state, pullRequest) = evolution;
        return new(id.Value, api.Name.Value, api.Version.Value, DecisionHistoryView.InstantText(at), author.Agent.Person, author.Agent.Client, reason, state, pullRequest?.Value);
    }
}
