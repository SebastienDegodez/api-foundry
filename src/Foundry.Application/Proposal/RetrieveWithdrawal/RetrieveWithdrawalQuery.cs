using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>Query: the withdrawal proposal of an automatic acceptance cancelled under that identifier, of the team space (E4.3).</summary>
public sealed record RetrieveWithdrawalQuery(TeamSpaceId TeamSpaceId, ProposalId WithdrawalId);
