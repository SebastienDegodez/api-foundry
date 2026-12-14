using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.UnitTest.TeamSpace;

/// <summary>The mappings of a team space that declares none: no scenario and no step is mapped.</summary>
public sealed class NoTeamMappings : ITeamMappingsGateway
{
    public ValueTask<GherkinMappings> GherkinAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        ValueTask.FromResult(Gherkin(teamSpaceId));

    public GherkinMappings Gherkin(TeamSpaceId teamSpaceId) => GherkinMappings.None();
}

/// <summary>The traffic mappings of a team space that declares none: no flow is bound.</summary>
public sealed class NoTeamTrafficMappings : ITeamTrafficMappingsGateway
{
    public ValueTask<TrafficMappings> TrafficAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        ValueTask.FromResult(Traffic(teamSpaceId));

    public TrafficMappings Traffic(TeamSpaceId teamSpaceId) => TrafficMappings.None();
}

/// <summary>No AI choice anywhere: a team space that allows no AI.</summary>
public sealed class NoTeamAiChoices : ITeamAiChoicesGateway
{
    public ValueTask<AiProvider?> AiProviderOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        ValueTask.FromResult(AiProviderOf(teamSpaceId));

    public AiProvider? AiProviderOf(TeamSpaceId teamSpaceId) => null;
}
