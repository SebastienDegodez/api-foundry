using Foundry.Application.Proposal.Published;
using Foundry.Application.Shared;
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
/// own branch. The pull request is the record of the change. The command returns nothing and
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
        var change = await TeamFolderPullRequests.PrepareAsync(reads, sources, wording, new(command.TeamSpaceId, command.Change, command.Author), cancellationToken);
        var delivery = PullRequestDelivery.Of(command.Change.Base, change.File, change.Description);
        // The forge call is the first write: it and the event finish under a budget, so a stop cannot leave a pull request
        // the forge opened untold. A failing handler never fails the opening.
        using WriteBudget budget = WriteBudget.After(ForgeWrites, cancellationToken);
        var opened = await forge.OpenAsync(delivery, budget.Token);
        await publisher.PublishAsync(new PullRequestOpened(command.TeamSpaceId, new PullRequestOrigin(command.Change.Edit.Kind, null), command.Change.Base, opened), budget.Token);
    }
}
