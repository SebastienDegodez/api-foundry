using Foundry.Application.Shared.TeamContext;
using Foundry.Application.Shared.Traffic;
using Foundry.Application.Traffic;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Design;
using Foundry.Application.TeamSpace;

namespace Foundry.UnitTest.ScenarioWorkflows;

/// <summary>What a team space brings to the workflows, read through the real published use cases over in-memory gateways.</summary>
internal static class TeamInputs
{
    internal static TeamWorkflowInputs Of<TTraffic>(
        TeamSpaceId team,
        ITeamLinkFilesGateway links,
        ITeamFolderGateway folder,
        TTraffic traffic,
        ITeamMappingsGateway? mappings = null,
        ITeamTransitionFilesGateway? transitions = null)
        where TTraffic : TimeProvider, IExchangeLog, ITeamTrafficSettingsGateway =>
        new(
            new TeamSpaceMappings(mappings ?? new ClaireMappings(team), ITeamTrafficMappingsGateway.None()),
            new RetrieveTeamLinksUseCase(links),
            new RetrieveTeamTransitionsUseCase(transitions ?? new ClaireTransitions(team)),
            new TeamSpaceSettings(folder, ITeamAiChoicesGateway.None()),
            new TrafficObservations(traffic, traffic, traffic));
}
