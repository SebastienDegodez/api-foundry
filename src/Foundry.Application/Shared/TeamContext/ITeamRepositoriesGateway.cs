using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Application.Shared.TeamContext;

/// <summary>
/// Reads the repositories a team space's settings allow (E1.1, E1.5, §11 Isolation); none when its settings name none.
/// </summary>
public interface ITeamRepositoriesGateway
{
    AllowedRepositories Repositories(TeamSpaceId teamSpaceId);

    /// <summary>The async twin of <see cref="Repositories"/>: the same repositories, read without blocking.</summary>
    ValueTask<AllowedRepositories> RepositoriesAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);
}
