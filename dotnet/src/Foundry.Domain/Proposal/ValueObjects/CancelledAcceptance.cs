namespace Foundry.Domain.Proposal;

public sealed record CancelledAcceptance(ProposalItemDecided Decided, Proposal? Withdrawal);
