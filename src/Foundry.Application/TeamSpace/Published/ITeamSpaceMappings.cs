using Foundry.Domain.SharedKernel;

namespace Foundry.Application.TeamSpace.Published;

/// <summary>
/// Published query interface of the mappings a team space declares in its <c>.foundry/mappings.yaml</c> (E1.3, E2.4, PRD §14),
/// as plain records. Synchronous while the downstream ports it serves are. Implemented by TeamSpaceMappings of Team context.
/// </summary>
public interface ITeamSpaceMappings
{
    /// <summary>Read without blocking.</summary>
    ValueTask<MappedScenarios> GherkinOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    /// <summary>Read without blocking.</summary>
    ValueTask<MappedFlows> TrafficOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);
}
