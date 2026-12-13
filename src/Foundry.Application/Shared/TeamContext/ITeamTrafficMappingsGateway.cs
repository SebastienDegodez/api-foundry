using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Application.Shared.TeamContext;

/// <summary>
/// Reads the section <c>traffic</c> of the <c>.foundry/mappings.yaml</c> of one team space, the flows it binds to an API
/// (E2.4, PRD §10, §14); none when the file, the section or its entries are missing or cannot be read.
/// </summary>
public interface ITeamTrafficMappingsGateway
{
    TrafficMappings Traffic(TeamSpaceId teamSpaceId);

    /// <summary>The traffic mappings of an instance that declares none: no flow is bound.</summary>
    static ITeamTrafficMappingsGateway None() => new NoTrafficMappings();

    private sealed class NoTrafficMappings : ITeamTrafficMappingsGateway
    {
        public TrafficMappings Traffic(TeamSpaceId teamSpaceId) => TrafficMappings.None();
    }
}
