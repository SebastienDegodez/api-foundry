using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Application.Shared.TeamContext;

/// <summary>Port: the setup of each team space.</summary>
public interface ITeamSetupsGateway
{
    SetupState State(TeamSpaceId teamSpaceId);

    TeamSetup? Setup(TeamSpaceId teamSpaceId);

    void Record(TeamSpaceId teamSpaceId, TeamSetup setup);

    /// <summary>The async twin of <see cref="State"/>: the same state, the configuration read without blocking.</summary>
    ValueTask<SetupState> StateAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    /// <summary>The async twin of <see cref="Setup"/>: the same choices, the configuration read without blocking.</summary>
    ValueTask<TeamSetup?> SetupAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    /// <summary>The async twin of <see cref="Record"/>: the same write, the configuration replaced without blocking.</summary>
    ValueTask RecordAsync(TeamSpaceId teamSpaceId, TeamSetup setup, CancellationToken cancellationToken);
}
