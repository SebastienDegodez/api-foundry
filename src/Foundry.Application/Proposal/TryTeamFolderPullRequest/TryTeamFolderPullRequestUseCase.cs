namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="TryTeamFolderPullRequestQuery"/>: the pull request the command would open, its file, branch, diff, title
/// and body, refused for every reason Foundry would refuse the opening. The forge is not asked: it may still refuse. Nothing is
/// opened nor written.
/// </summary>
public sealed class TryTeamFolderPullRequestUseCase(IOpenTeamFolderSources reads, ITeamFolderRevisionSources sources, ITeamFolderWording wording)
{
    public async ValueTask<TeamFolderChangePreviewViewModel> HandleAsync(TryTeamFolderPullRequestQuery query, CancellationToken cancellationToken) =>
        (await TeamFolderPullRequests.PrepareAsync(reads, sources, wording, new(query.TeamSpaceId, query.Change, query.Author), cancellationToken)).Shown();
}
