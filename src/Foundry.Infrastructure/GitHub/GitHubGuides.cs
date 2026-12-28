using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Forges;
using Foundry.Infrastructure.JsonTrees;

namespace Foundry.Infrastructure.GitHub;

/// <summary>
/// The guides of the APIs on GitHub, read as the GitHub App with a token limited to the repository and to <c>contents: read</c>: the
/// files of the folder with their size (<c>GET /repos/{owner}/{repo}/contents/{folder}?ref=…</c>), the text of one by its blob
/// (<c>GET …/git/blobs/{sha}</c>), and the date of the last commit that changed it (<c>GET …/commits?path=…&amp;sha=…&amp;per_page=1</c>).
/// </summary>
internal sealed class GitHubGuides(GitHubApp app) : IGuideForge
{
    public async Task<IReadOnlyList<GuideFile>> FilesInAsync(GuideFolder folder, CancellationToken cancellationToken) =>
        [.. (await ReadAsync(folder, "/contents/" + EscapedPath(folder.Path) + On("?ref=", folder), cancellationToken).ConfigureAwait(false) ?? JsonTree.Missing).Elements()
            .Where(entry => entry.Path("type").AsText(string.Empty) == "file")
            .Select(entry => new GuideFile(entry.Path("name").AsText(), new GuideContent(new BlobId(entry.Path("sha").AsText()), entry.Path("size").AsLong(0))))];

    public async Task<GuideText?> TextOfAsync(GuideFolder folder, GuideFile file, CancellationToken cancellationToken)
    {
        if (await ReadAsync(folder, "/git/blobs/" + Uri.EscapeDataString(file.Content.Id.Value), cancellationToken).ConfigureAwait(false) is not { } blob)
        {
            return null;
        }

        var commits = await ReadAsync(folder, "/commits?path=" + Uri.EscapeDataString(folder.Path + "/" + file.Name) + On("&sha=", folder) + "&per_page=1", cancellationToken).ConfigureAwait(false);
        var last = (commits ?? JsonTree.Missing).Elements().FirstOrDefault(JsonTree.Missing);
        return ForgeGuideTexts.Of(BytesIn(blob), last.Path("commit").Path("committer").Path("date"));
    }

    private static byte[] BytesIn(JsonTree blob)
    {
        try
        {
            return Convert.FromBase64String(blob.Path("content").AsText());
        }
        catch (FormatException unreadable)
        {
            throw new CatalogueRepositoryUnavailableException(unreadable);
        }
    }

    private static string On(string parameter, GuideFolder folder) => folder.Revision is null ? string.Empty : parameter + Uri.EscapeDataString(folder.Revision);

    private static string EscapedPath(string path) => string.Join('/', path.Split('/').Select(Uri.EscapeDataString));

    /// <summary>A read of a repository the App is installed on; none where it is not, or when GitHub finds nothing (404), no commit (409) or no such revision (422).</summary>
    private async Task<JsonTree?> ReadAsync(GuideFolder folder, string path, CancellationToken cancellationToken)
    {
        try
        {
            if (await app.InstallationOnAsync(folder.Repository, cancellationToken).ConfigureAwait(false) is not { } installation)
            {
                return null;
            }

            var token = await app.TokenForAsync(installation, folder.Repository, GitHubApp.ReadContents, cancellationToken).ConfigureAwait(false);
            var answer = await app.Api.GetAsync("/repos/" + folder.Repository.Value + path, token.Value, cancellationToken).ConfigureAwait(false);
            return answer.Is(404) || answer.Is(409) || answer.Is(422) ? null : GitHubApp.Succeeded(answer);
        }
        catch (GitHubUnreachableException unreachable)
        {
            throw new CatalogueRepositoryUnavailableException(unreachable);
        }
    }
}
