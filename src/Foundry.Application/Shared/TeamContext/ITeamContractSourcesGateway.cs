using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.TeamContext;

/// <summary>Port: which source of a contract the team space holds as the primary one.</summary>
public interface ITeamContractSourcesGateway
{
    /// <summary>The source, read without blocking.</summary>
    ValueTask<PrimarySource> PrimarySourceAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);
}
