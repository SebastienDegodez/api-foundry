using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.TeamContext;

/// <summary>Port: which source of a contract the team space holds as the primary one.</summary>
public interface ITeamContractSourcesGateway
{
    PrimarySource PrimarySource(TeamSpaceId teamSpaceId);

    /// <summary>The async twin of <see cref="PrimarySource"/>: the same source, read without blocking.</summary>
    ValueTask<PrimarySource> PrimarySourceAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);
}
