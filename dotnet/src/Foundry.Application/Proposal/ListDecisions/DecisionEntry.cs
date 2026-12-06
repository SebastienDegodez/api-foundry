using Foundry.Domain.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// One decision of the journal: who decided what, why and when, and the delivery that followed once the proposal is
/// approved (E1.13).
/// </summary>
public sealed record DecisionEntry(ProposalId ProposalId, ReviewItemKey Item, VerdictKind Decision, DecisionReason Reason,
    Reviewer Reviewer, DateTimeOffset DecidedAt, ArchiveName? Delivery)
{
    internal static DecisionEntry Of(ProposalItemDecided decided, ArchiveName? delivery) =>
        new(decided.Item.ProposalId, decided.Item.Key, decided.Ruling.Verdict.Decision, decided.Ruling.Verdict.Reason,
            decided.Ruling.Stamp.Reviewer, decided.Ruling.Stamp.DecidedAt, delivery);
}
