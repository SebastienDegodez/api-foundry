using Foundry.Api.Shared;
using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;

namespace Foundry.Api.Proposals;

/// <summary>
/// The evolutions proposed for the contracts of the APIs of a team space, the most recent first (FR-204): each with its API and the version the
/// agent read, when it was proposed (ISO-8601, UTC), the team space, the person and the agent that propose it, why, and its changes.
/// </summary>
internal sealed record ContractEvolutionListView(IReadOnlyList<ContractEvolutionListView.ContractEvolutionView> Evolutions)
{
    internal sealed record ContractEvolutionView(
        string Id, string Api, string Version, string ProposedAt, string TeamSpace, string Person, string Agent, string Reason, IReadOnlyList<ChangedPassageView> Changes);

    /// <summary>A change, from that line of the contract on: each line <c>UNCHANGED</c>, <c>REMOVED</c> or <c>ADDED</c>.</summary>
    internal sealed record ChangedPassageView(int Line, IReadOnlyList<ChangedLineView> Lines);

    internal sealed record ChangedLineView(string Kind, string Text);

    public static ContractEvolutionListView Of(ContractEvolutionListViewModel listed) => new([.. listed.Evolutions.Select(Of)]);

    private static ContractEvolutionView Of(ContractEvolutionViewModel evolution)
    {
        var (id, (author, at), (api, rationale), _, _) = evolution;
        return new(id.Value, api.Name.Value, api.Version.Value, DecisionHistoryView.InstantText(at), author.Space.Value, author.Agent.Person, author.Agent.Client,
            rationale.Reason, [.. rationale.Changes.Select(change => Of(change.Passage))]);
    }

    private static ChangedPassageView Of(ChangedPassage passage) =>
        new(passage.Line, [.. passage.Lines.Stream().Select(line => new ChangedLineView(EnumText.Upper(line.Change), line.Text))]);
}
