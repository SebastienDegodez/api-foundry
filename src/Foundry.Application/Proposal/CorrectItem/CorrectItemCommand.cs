using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>Command: a person corrects one value of an item of a proposal (E5.1); the item then awaits a decision again.</summary>
public sealed record CorrectItemCommand(ProposalId ProposalId, TeamSpaceId TeamSpaceId, ReviewItemKey Key, Reviewer Reviewer, Correction Correction);
