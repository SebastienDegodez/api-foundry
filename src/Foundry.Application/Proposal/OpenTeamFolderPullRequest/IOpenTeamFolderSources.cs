using Foundry.Application.Shared;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Application.Proposal;

/// <summary>
/// Port: what opening a team folder pull request reads before the forge is reached, each read answered by its own source: the user,
/// the repositories a team space's settings name, the ones an administrator bound to it, the owner of a repository and the
/// language of the team space's pull requests. The decisions stay with the caller and the domain; the adapter only reads
/// and forwards.
/// </summary>
public interface IOpenTeamFolderSources
{
    /// <summary>The user the pull request is opened for, whose right the edit asks.</summary>
    IUserAuthorization User();

    /// <summary>The repositories the team space's settings name.</summary>
    ValueTask<AllowedRepositories> SettingsOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    /// <summary>The repositories an administrator bound to the team space.</summary>
    ValueTask<BoundRepositories> BoundToAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    /// <summary>The owner of that repository: the team spaces bound to it, common when none.</summary>
    ValueTask<ApiOwner> OwnerOfAsync(RepositoryName repository, CancellationToken cancellationToken);

    /// <summary>The language of the team space's pull requests.</summary>
    ValueTask<Language> LanguageOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);
}
