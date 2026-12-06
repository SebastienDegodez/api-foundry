using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>Query: read a proposal for review (E1.5, E1.10).</summary>
public sealed record RetrieveProposalQuery(ProposalId ProposalId, TeamSpaceId TeamSpaceId);
