using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Port: the flows the team folder maps to APIs (E2.4, PRD §14), read by Test design's traffic flows. Test design reads no
/// team folder itself: the composition root answers it through Team context's published <c>ITeamSpaceMappings</c>.
/// Holds only the read Test design makes.
/// </summary>
public interface ITrafficMappings
{
    /// <summary>The read, without blocking.</summary>
    ValueTask<MappedFlows> OfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);
}
