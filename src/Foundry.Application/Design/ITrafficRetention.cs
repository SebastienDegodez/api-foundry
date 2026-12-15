using Foundry.Domain.SharedKernel;
using Foundry.Domain.Traffic;

namespace Foundry.Application.Design;

/// <summary>
/// Port: how long the team space keeps its traffic (§11 Données, FR-102, FR-103): 7 days unless its team sets another
/// number of days. Answered by Team context's published query.
/// </summary>
public interface ITrafficRetention
{
    ValueTask<RetentionPeriod> RetentionOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);
}
