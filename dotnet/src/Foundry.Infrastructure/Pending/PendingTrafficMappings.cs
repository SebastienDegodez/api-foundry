using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Infrastructure.Pending;

/// <summary>
/// Stands for the section <c>traffic</c> of each team's <c>.foundry/mappings.yaml</c> (Java's <c>FileSystemTeamMappings</c>,
/// being ported in its own story): no flow is bound by a mapping, so each flow is bound by its label or its host alone,
/// or listed unmatched, never bound to an API its team did not name.
/// </summary>
public sealed class PendingTrafficMappings : ITeamTrafficMappingsGateway
{
    public TrafficMappings Traffic(TeamSpaceId teamSpaceId) => TrafficMappings.None();
}
