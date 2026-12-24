using Foundry.Application.Shared;
using Foundry.Domain.SharedKernel;
using static Foundry.Application.Proposal.DeliveryPreviewViewModel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="PreviewTeamFolderChangeQuery"/> (E5.3): the pull request the edit would open, its file, branch, diff,
/// title and body, and the flags of its no-secret check. A user without the right the edit asks is refused first (A2.2). An edit a generation could not read is refused, so no pull request
/// is prepared; nothing is written.
/// </summary>
public sealed class PreviewTeamFolderChangeUseCase(
    ITeamFolderRevisionSources sources, IPullRequestLanguagesGateway languages, ITeamFolderWording wording,
    IUserAuthorization user)
{
    public async ValueTask<TeamFolderChangePreviewViewModel> HandleAsync(PreviewTeamFolderChangeQuery query, CancellationToken cancellationToken)
    {
        query.Edit.RequireRightOf(user, query.TeamSpaceId);
        var revision = await query.Edit.RevisedByAsync(sources, query.TeamSpaceId, cancellationToken);
        var change = TeamFolderChanges.Prepare(revision, wording, query.Edit, query.Author,
            await languages.OfAsync(query.TeamSpaceId, cancellationToken));
        return new TeamFolderChangePreviewViewModel(
            change.File.Path.Value,
            change.File.Branch().Value,
            change.Differences.Added(),
            change.Differences.Removed(),
            change.Differences.Stream().Select(line => new DiffLine(Enum.Parse<LineKind>(line.Change.ToString()), line.Text)).ToValueList(),
            change.Description.Title.Value,
            change.Description.Body.Value,
            change.Flags);
    }
}
