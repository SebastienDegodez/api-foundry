using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>Read model: the proposed contracts of a team space, the most recent first (FR-107).</summary>
public sealed record ProposedContractListViewModel(ValueList<ProposedContractSummary> Contracts);

/// <summary>
/// Read model: one proposed contract as the team space lists it: its id, its flow, when it was proposed, how many
/// operations it has, its state and, once decided, who decided and when (FR-107, E1.13).
/// </summary>
public sealed record ProposedContractSummary(
    string Id,
    string Flow,
    DateTimeOffset ProposedAt,
    int Operations,
    Decision State,
    string? DecidedBy,
    DateTimeOffset? DecidedAt)
{
    internal static ProposedContractSummary Of(ProposedContractViewModel contract) => new(contract.Id, contract.Flow,
        contract.ProposedAt, contract.Operations.Count, contract.State, contract.DecidedBy, contract.DecidedAt);
}
