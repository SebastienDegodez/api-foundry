using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Proposal;
using Foundry.Domain.TeamContext;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="OpenTeamFolderPullRequestCommand"/> (E5.3, principle 1). A base repository the team space does not
/// reach is refused first, as one the forge does not reach (<see cref="ForgeRepositoryNotFoundException"/>, §11 Isolation);
/// a repository an administrator bound more narrowly to another team is that team's
/// (<c>RepositoryOwnedByAnotherTeamException</c>, API ownership rule). Then the edit is revised again, so an edit a
/// generation could not read never reaches the forge, and the forge opens the pull request of the one revised file on its
/// own branch. Foundry remembers nothing: the pull request is the record of the change.
/// </summary>
public sealed class OpenTeamFolderPullRequestUseCase(
    ITeamRepositoryReads reads,
    IRepositoryOwners owners,
    ITeamFolderRevisionSources sources,
    IPullRequestLanguagesGateway languages,
    ITeamFolderWording wording,
    IPullRequestForgeGateway forge)
{
    private readonly TeamFolderChanges changes = new(sources, languages, wording);

    public OpenedPullRequest Handle(OpenTeamFolderPullRequestCommand command)
    {
        if (!reads.SettingsOf(command.TeamSpaceId).Reaches(command.Base.Repository, () => reads.BoundTo(command.TeamSpaceId)))
        {
            throw new ForgeRepositoryNotFoundException(command.Base);
        }

        var repository = command.Base.Repository;
        owners.OwnerOf(repository).RequireChangeBy(command.TeamSpaceId, repository);
        var change = changes.Prepare(command.TeamSpaceId, command.Edit, command.Author);
        return forge.Open(PullRequestDelivery.Of(command.Base, change.File, change.Description));
    }
}
