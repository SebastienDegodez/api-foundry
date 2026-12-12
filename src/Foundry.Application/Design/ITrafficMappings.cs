using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Port: the flows the team folder maps to APIs (E2.4, PRD §14), read by Test design's traffic flows. Test design reads no
/// team folder itself: the composition root answers it through Team context's <c>RetrieveTrafficMappingsUseCase</c>.
/// Holds only the read Test design makes.
/// </summary>
public interface ITrafficMappings
{
    MappedFlows Of(TeamSpaceId teamSpaceId);
}
