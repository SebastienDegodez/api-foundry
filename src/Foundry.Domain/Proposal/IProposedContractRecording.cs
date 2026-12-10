using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>
/// Everything a proposed contract holds, told to whoever reads or keeps it (a read model, a store): the contract answers
/// through these calls instead of exposing its state, and misses nothing <see cref="ProposedContract.Recall"/> needs to
/// rebuild it. The calls come in this order: identity, content, timeline.
/// </summary>
/// <remarks>
/// Kept in Domain on purpose, as <see cref="IProposalRecording"/>: the aggregate tells about itself to the recording it
/// receives as a parameter, and Domain cannot reference Application.
/// </remarks>
public interface IProposedContractRecording
{
    void Identity(ProposedContractId id, TeamSpaceId teamSpaceId);

    void Content(ProposedContractContent content);

    void Timeline(ReviewTimeline timeline);
}
