namespace Foundry.Domain.Proposal;

public sealed record AcceptanceSafeguards(Func<bool> Deliverable, Action<ProposalItemDecided> Journal);
