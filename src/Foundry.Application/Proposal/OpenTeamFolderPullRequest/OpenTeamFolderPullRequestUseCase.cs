using Foundry.Application.Proposal.Published;
using Foundry.Application.Shared;
using Foundry.Domain.Access;
using Foundry.Domain.Proposal;
using Foundry.Domain.TeamContext;
using Foundry.SharedKernel.Events;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="OpenTeamFolderPullRequestCommand"/> (E5.3, principle 1). A user without the right the edit asks is refused
/// first (A2.2). A base repository the team space does not reach is refused next, as one the forge does not reach (<see cref="ForgeRepositoryNotFoundException"/>, §11 Isolation);
/// a repository an administrator bound more narrowly to another team is that team's
/// (<c>RepositoryOwnedByAnotherTeamException</c>, API ownership rule). Then the edit is revised again, so an edit a
/// generation could not read never reaches the forge, and the forge opens the pull request of the one revised file on its
/// own branch. Foundry remembers nothing: the pull request is the record of the change. The command returns nothing and
/// publishes <see cref="PullRequestOpened"/>; the entry point reads the opening back with
/// <see cref="RetrieveOpenedTeamFolderPullRequestQuery"/>, by the same identifier.
/// </summary>
public sealed class OpenTeamFolderPullRequestUseCase(
    IOpenTeamFolderSources reads,
    ITeamFolderRevisionSources sources,
    ITeamFolderWording wording,
    IPullRequestForgeGateway forge,
    IDomainEventPublisher publisher)
{
    /// <summary>The time the forge call and the event may take once the stop token was last checked.</summary>
    private static readonly TimeSpan ForgeWrites = TimeSpan.FromSeconds(30);

    public async Task HandleAsync(OpenTeamFolderPullRequestCommand command, CancellationToken cancellationToken)
    {
        reads.User().RequireTokenPermission(TokenAbility.Proposal);
        command.Change.Edit.RequireRightOf(reads.User(), command.TeamSpaceId);
        var @base = command.Change.Base;
        if (!(await reads.SettingsOfAsync(command.TeamSpaceId, cancellationToken)).Reaches(@base.Repository, await reads.BoundToAsync(command.TeamSpaceId, cancellationToken)))
        {
            throw new ForgeRepositoryNotFoundException(@base);
        }

        var repository = @base.Repository;
        (await reads.OwnerOfAsync(repository, cancellationToken)).RequireChangeBy(command.TeamSpaceId, repository);
        var revision = await command.Change.Edit.RevisedByAsync(sources, command.TeamSpaceId, cancellationToken);
        var change = TeamFolderChanges.Prepare(revision, wording, command.Change.Edit, command.Author,
            await reads.LanguageOfAsync(command.TeamSpaceId, cancellationToken));
        var delivery = PullRequestDelivery.Of(@base, change.File, change.Description);
        // The forge call is the first write: it and the event finish under a budget, so a stop cannot leave a pull request
        // the forge opened untold. A failing handler never fails the opening.
        using WriteBudget budget = WriteBudget.After(ForgeWrites, cancellationToken);
        var opened = await forge.OpenAsync(delivery, budget.Token);
        await publisher.PublishAsync(new PullRequestOpened(delivery.Branch().Value, opened.Address.OriginalString), budget.Token);
    }
}
