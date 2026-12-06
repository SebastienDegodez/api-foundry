using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>Query: preview what approving a proposal would let out of Foundry, and why (E1.10).</summary>
public sealed record PreviewDeliveryQuery(ProposalId ProposalId, TeamSpaceId TeamSpaceId);
