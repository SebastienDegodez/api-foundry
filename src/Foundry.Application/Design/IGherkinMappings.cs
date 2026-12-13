using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Port: the Gherkin mappings a team space declared in its <c>.foundry/mappings.yaml</c> (E1.3), read by Test design's scenario
/// linking. Test design reads no mapping file itself: the composition root answers it through Team context's
/// <c>RetrieveGherkinMappingsUseCase</c>. Holds only the read Test design makes.
/// </summary>
public interface IGherkinMappings
{
    MappedScenarios Of(TeamSpaceId teamSpaceId);
}
