namespace Foundry.Domain.Proposal;

internal sealed record MergeSubject(ProposalIdentity Proposal, MergeTarget Target);
