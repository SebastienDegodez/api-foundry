using Foundry.Application.Proposal;

namespace Foundry.Api.Proposals;

/// <summary>
/// The proposed contracts of the team space, the most recent first (FR-107): per contract its id, its flow, when it was
/// proposed (ISO-8601, UTC), how many operations it has, its state (<c>pending</c>, <c>accepted</c>, <c>rejected</c>) and,
/// once decided, who decided and when.
/// </summary>
internal sealed record ProposedContractListView(IReadOnlyList<ProposedContractListView.ProposedContractEntryView> Contracts)
{
    internal sealed record ProposedContractEntryView(
        string Id,
        string Flow,
        string ProposedAt,
        int Operations,
        string State,
        string? DecidedBy,
        string? DecidedAt);

    public static ProposedContractListView Of(ProposedContractListViewModel listed) => new(
        [.. listed.Contracts.Select(contract => new ProposedContractEntryView(contract.Id, contract.Flow,
            DecisionHistoryView.InstantText(contract.ProposedAt), contract.Operations, EnumText.Lower(contract.State), contract.DecidedBy,
            contract.DecidedAt is { } decidedAt ? DecisionHistoryView.InstantText(decidedAt) : null))]);
}
