using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Application.Shared.TeamContext;

/// <summary>Port: the setup of each team space.</summary>
public interface ITeamSetupsGateway
{
    SetupState State(TeamSpaceId teamSpaceId);

    TeamSetup? Setup(TeamSpaceId teamSpaceId);

    void Record(TeamSpaceId teamSpaceId, TeamSetup setup);
}
