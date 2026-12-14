using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Application.Shared.TeamContext;

/// <summary>Port: the setup of each team space.</summary>
public interface ITeamSetupsGateway
{
    /// <summary>The state, the configuration read without blocking.</summary>
    ValueTask<SetupState> StateAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    /// <summary>The choices, the configuration read without blocking.</summary>
    ValueTask<TeamSetup?> SetupAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    /// <summary>The write, the configuration replaced without blocking.</summary>
    ValueTask RecordAsync(TeamSpaceId teamSpaceId, TeamSetup setup, CancellationToken cancellationToken);
}
