using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// The automatic merges of the instance (E4.3): the one of a proposal of a team space, and every one still awaiting the
/// forge. Kept as the proposals are. Port of the Java <c>AutomaticMerges</c>.
/// </summary>
public interface IAutomaticMerges
{
    void Save(AutomaticMerge merge);

    AutomaticMerge? Find(ProposalId proposal, TeamSpaceId teamSpace);

    IReadOnlyList<AutomaticMerge> Awaiting();
}
