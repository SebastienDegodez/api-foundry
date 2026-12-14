using Foundry.Domain.SharedKernel;

namespace Foundry.Application.TeamSpace.Published;

/// <summary>
/// Published query interface of the mappings a team space declares in its <c>.foundry/mappings.yaml</c> (E1.3, E2.4, PRD §14),
/// as plain records. Synchronous while the downstream ports it serves are. Implemented by TeamSpaceMappings of Team context.
/// </summary>
public interface ITeamSpaceMappings
{
    /// <summary>The scenario references and the step patterns of the team space, each with its operation, in file order (E1.3).</summary>
    MappedScenarios GherkinOf(TeamSpaceId teamSpaceId);

    /// <summary>The flows the team space binds to an API, in file order (E2.4, PRD §14).</summary>
    MappedFlows TrafficOf(TeamSpaceId teamSpaceId);

    /// <summary>Async twin of <see cref="GherkinOf"/>.</summary>
    ValueTask<MappedScenarios> GherkinOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    /// <summary>Async twin of <see cref="TrafficOf"/>.</summary>
    ValueTask<MappedFlows> TrafficOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);
}
