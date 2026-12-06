using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>Command: a person approves a whole proposal (E1.5).</summary>
public sealed record ApproveProposalCommand(ProposalId ProposalId, TeamSpaceId TeamSpaceId);
