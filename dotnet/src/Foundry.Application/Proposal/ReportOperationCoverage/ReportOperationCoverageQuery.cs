using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Query: the coverage per operation of what a proposal would let out, for the operations of its contract, in their order
/// (E1.6, E5.2).
/// </summary>
public sealed record ReportOperationCoverageQuery(ProposalId ProposalId, TeamSpaceId TeamSpaceId, ValueList<OperationKey> Operations);
