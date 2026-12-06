using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>Command: a person accepts one item of a proposal (E1.5, E1.13).</summary>
public sealed record AcceptItemCommand(ProposalId ProposalId, TeamSpaceId TeamSpaceId, ReviewItemKey Key, Reviewer Reviewer);
