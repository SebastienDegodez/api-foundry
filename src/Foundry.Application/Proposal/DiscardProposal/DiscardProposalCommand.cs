using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>Command: a person takes back a proposal of their team space, which nobody reviews nor delivers any more.</summary>
public sealed record DiscardProposalCommand(ProposalId ProposalId, TeamSpaceId TeamSpaceId);
