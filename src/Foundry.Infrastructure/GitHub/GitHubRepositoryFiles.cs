using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Forges;
using Foundry.Infrastructure.JsonTrees;

namespace Foundry.Infrastructure.GitHub;

/// <summary>
/// What the teams write beside their contracts on GitHub, read as the GitHub App with a token limited to the repository and to <c>contents: read</c>: the
/// files of the folder with their size (<c>GET /repos/{owner}/{repo}/contents/{folder}?ref=…</c>), the text of one by its blob
/// (<c>GET …/git/blobs/{sha}</c>), and the date of the last commit that changed it (<c>GET …/commits?path=…&amp;sha=…&amp;per_page=1</c>).
/// </summary>
internal sealed class GitHubRepositoryFiles(GitHubApp app) : IRepositoryFilesForge
{
    public async Task<IReadOnlyList<RepositoryFile>> FilesInAsync(RepositoryFolder folder, CancellationToken cancellationToken) =>
        await ReadAsync<IReadOnlyList<RepositoryFile>>(folder, async token =>
            [.. (await FoundAsync(folder, "/contents/" + EscapedPath(folder.Path) + On("?ref=", folder), token, cancellationToken).ConfigureAwait(false) ?? JsonTree.Missing).Elements()
                .Where(entry => entry.Path("type").AsText(string.Empty) == "file")
                .Select(entry => new RepositoryFile(entry.Path("name").AsText(), new RepositoryContent(new BlobId(entry.Path("sha").AsText()), entry.Path("size").AsLong(0))))], cancellationToken).ConfigureAwait(false) ?? [];

    public Task<RepositoryText?> TextOfAsync(RepositoryFolder folder, RepositoryFile file, CancellationToken cancellationToken) => ReadAsync(folder, async token =>
    {
        if (await FoundAsync(folder, "/git/blobs/" + Uri.EscapeDataString(file.Content.Id.Value), token, cancellationToken).ConfigureAwait(false) is not { } blob)
        {
            return null;
        }

        var commits = await FoundAsync(folder, "/commits?path=" + Uri.EscapeDataString(folder.PathOf(file)) + On("&sha=", folder) + "&per_page=1", token, cancellationToken).ConfigureAwait(false);
        var last = (commits ?? JsonTree.Missing).Elements().FirstOrDefault(JsonTree.Missing);
        return ForgeFileTexts.Of(BytesIn(blob), last.Path("commit").Path("committer").Path("date"));
    }, cancellationToken);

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

    private static string On(string parameter, RepositoryFolder folder) => folder.Revision is null ? string.Empty : parameter + Uri.EscapeDataString(folder.Revision);

    private static string EscapedPath(string path) => string.Join('/', path.Split('/').Select(Uri.EscapeDataString));

    /// <summary>What GitHub holds at this path of the repository; none when it finds nothing (404), no commit (409) or no such revision (422).</summary>
    private async Task<JsonTree?> FoundAsync(RepositoryFolder folder, string path, InstallationToken token, CancellationToken cancellationToken)
    {
        var answer = await app.Api.GetAsync("/repos/" + folder.Repository.Value + path, token.Value, cancellationToken).ConfigureAwait(false);
        return answer.Is(404) || answer.Is(409) || answer.Is(422) ? null : GitHubApp.Succeeded(answer);
    }

    /// <summary>The reads of one repository the App is installed on, with one token; none where it is not.</summary>
    private async Task<T?> ReadAsync<T>(RepositoryFolder folder, Func<InstallationToken, Task<T?>> reads, CancellationToken cancellationToken)
        where T : class
    {
        try
        {
            if (await app.InstallationOnAsync(folder.Repository, cancellationToken).ConfigureAwait(false) is not { } installation)
            {
                return null;
            }

            return await reads(await app.TokenForAsync(installation, folder.Repository, GitHubApp.ReadContents, cancellationToken).ConfigureAwait(false)).ConfigureAwait(false);
        }
        catch (GitHubUnreachableException unreachable)
        {
            throw new CatalogueRepositoryUnavailableException(unreachable);
        }
    }
}
