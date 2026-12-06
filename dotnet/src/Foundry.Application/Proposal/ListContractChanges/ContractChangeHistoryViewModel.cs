using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Read model: the pull requests of the contract changes of a team space, most recent first (E1.13, PRD §19 Vue
/// d'ensemble, zone 8).
/// </summary>
public sealed record ContractChangeHistoryViewModel(ValueList<ContractChangeDelivered> Deliveries);
