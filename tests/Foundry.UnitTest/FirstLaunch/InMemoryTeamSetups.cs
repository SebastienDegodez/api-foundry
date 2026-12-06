using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.UnitTest.FirstLaunch;

/// <summary>The team folders of the instance, in memory.</summary>
internal sealed class InMemoryTeamSetups : ITeamSetupsGateway
{
    private readonly Dictionary<TeamSpaceId, TeamSetup> recorded = [];

    public SetupState State(TeamSpaceId teamSpaceId) =>
        recorded.ContainsKey(teamSpaceId) ? SetupState.SetUp : SetupState.FirstLaunch;

    public TeamSetup? Setup(TeamSpaceId teamSpaceId) => recorded.GetValueOrDefault(teamSpaceId);

    public void Record(TeamSpaceId teamSpaceId, TeamSetup setup) => recorded[teamSpaceId] = setup;
}
