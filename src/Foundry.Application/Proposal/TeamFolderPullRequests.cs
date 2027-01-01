using Foundry.Application.Shared;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// What a pull request of the team folder holds (E5.3), once every reason to refuse it is ruled out: the use case that opens
/// one and the one that only tries it ask it the same way, so that a try is refused as the opening would be. Nothing is
/// written, and the forge is not asked. The use cases pass their own ports.
/// </summary>
internal static class TeamFolderPullRequests
{
    public static async ValueTask<TeamFolderChanges.PreparedChange> PrepareAsync(IOpenTeamFolderSources reads, ITeamFolderRevisionSources sources,
        ITeamFolderWording wording, Asked asked, CancellationToken cancellationToken)
    {
        reads.User().RequireReviewer();
        asked.Change.Edit.RequireRightOf(reads.User(), asked.TeamSpaceId);
        var @base = asked.Change.Base;
        if (!(await reads.SettingsOfAsync(asked.TeamSpaceId, cancellationToken)).Reaches(@base.Repository, await reads.BoundToAsync(asked.TeamSpaceId, cancellationToken)))
        {
            throw new ForgeRepositoryNotFoundException(@base);
        }

        (await reads.OwnerOfAsync(@base.Repository, cancellationToken)).RequireChangeBy(asked.TeamSpaceId, @base.Repository);
        var revision = await asked.Change.Edit.RevisedByAsync(sources, asked.TeamSpaceId, cancellationToken);
        return TeamFolderChanges.Prepare(revision, wording, asked.Change.Edit, asked.Author,
            await reads.LanguageOfAsync(asked.TeamSpaceId, cancellationToken));
    }

    /// <summary>The pull request asked, or tried: the team space, the change and its base branch, and who makes it.</summary>
    public sealed record Asked(TeamSpaceId TeamSpaceId, TeamFolderChangeId Change, Reviewer Author);
}
