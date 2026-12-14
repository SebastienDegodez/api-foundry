using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Port: the Gherkin mappings a team space declared in its <c>.foundry/mappings.yaml</c> (E1.3), read by Test design's scenario
/// linking. Test design reads no mapping file itself: the composition root answers it through Team context's
/// published <c>ITeamSpaceMappings</c>. Holds only the read Test design makes.
/// </summary>
public interface IGherkinMappings
{
    ValueTask<MappedScenarios> OfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);
}
