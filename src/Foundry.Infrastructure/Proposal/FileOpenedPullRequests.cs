using System.Text;
using Foundry.Application.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Proposal;

/// <summary>
/// The pull requests each team space opened, on disk beside the decision journal (#1207): one JSON document each
/// (<see cref="TeamDocuments"/>) in <c>&lt;directory&gt;/&lt;team space&gt;/opened-pull-requests</c>.
/// </summary>
internal sealed class FileOpenedPullRequests(string directory) : IOpenedPullRequestsGateway
{
    private readonly string directory = Path.GetFullPath(directory);

    public async Task RememberAsync(TeamSpaceId teamSpaceId, TeamPullRequest opened, CancellationToken cancellationToken)
    {
        var document = DocumentOf(teamSpaceId, PullRequestId.Of(opened.Location.Address()));
        TeamDocuments.Prepare(document);
        await StoreFiles.ReplaceAsync(document, Encoding.UTF8.GetBytes(StoredTeamPullRequest.TextOf(opened)), cancellationToken).ConfigureAwait(false);
    }

    public async Task<TeamPullRequest?> FindAsync(TeamSpaceId teamSpaceId, PullRequestId id, CancellationToken cancellationToken)
    {
        var document = DocumentOf(teamSpaceId, id);
        return File.Exists(document) && !TeamDocuments.IsLinked(document)
            ? StoredTeamPullRequest.Read(await File.ReadAllTextAsync(document, cancellationToken).ConfigureAwait(false))
            : null;
    }

    private string DocumentOf(TeamSpaceId teamSpace, PullRequestId id) => TeamDocuments.FileOf(directory, teamSpace, "opened-pull-requests", id.Value) + ".json";
}
