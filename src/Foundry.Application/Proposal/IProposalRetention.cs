using Foundry.Domain.SharedKernel;
using Foundry.Domain.Traffic;

namespace Foundry.Application.Proposal;

/// <summary>
/// Port: how long the team space keeps its proposals (EP-008-S06 AC-03, §11 Données, H3): as long as its traffic, 7 days
/// unless its team sets another number of days. Answered by Team context's published query.
/// </summary>
public interface IProposalRetention
{
    ValueTask<RetentionPeriod> RetentionOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);
}
