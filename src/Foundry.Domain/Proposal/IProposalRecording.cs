using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>
/// Everything a proposal holds, told to whoever keeps it beyond the process (a store, EP-008-S06, PRD §11
/// Scalability): unlike a <see cref="ProposalDescription"/>, it misses nothing a <see cref="ProposalRecall"/> needs
/// to rebuild the same proposal. The calls come in this order: identity, delivery, edited (when a person wrote the
/// text), approved (once approved), each item, notes, notices.
/// </summary>
/// <remarks>
/// Kept in Domain on purpose: the proposal tells everything it holds to the recording it receives as a parameter, and Domain cannot reference Application, so a port declared there could not be named
/// by an aggregate method.
/// </remarks>
public interface IProposalRecording
{
    void Identity(ProposalId id, TeamSpaceId teamSpaceId);

    void Delivery(ProposedDelivery proposed);

    void Edited(PullRequestText text);

    void Approved(DeliveryContent content);

    void Item(ReviewItemKey key, Provenance provenance, Severity severity, Decision decision);

    void Notes(IReadOnlyList<ProposalNote> notes);

    void Notices(IReadOnlyList<Notice> notices);
}
