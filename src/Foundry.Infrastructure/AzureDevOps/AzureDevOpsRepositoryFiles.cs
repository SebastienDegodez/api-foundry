using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Forges;

namespace Foundry.Infrastructure.AzureDevOps;

/// <summary>
/// What the teams write beside their contracts on Azure Repos, read with Foundry's token (« Code (Read) »): the files of the folder
/// (<c>GET …/items?scopePath=/{folder}&amp;recursionLevel=OneLevel</c>), which tells no size, the bytes of one
/// (<c>GET …/items?path=…</c>), and the date of the last commit that changed it (<c>GET …/commits?searchCriteria.itemPath=…&amp;searchCriteria.$top=1</c>).
/// </summary>
internal sealed class AzureDevOpsRepositoryFiles(AzureDevOpsApi api) : IRepositoryFilesForge
{
    private const string Descriptor = "versionDescriptor";

    /// <summary>Enough of a file to tell that it is too long, its mark of UTF-8 and its last cut letter put aside: a file of any size is never read whole.</summary>
    private const long MostBytes = (RepositoryText.LongestKilobytes + 1) * 1024L;

    public Task<IReadOnlyList<RepositoryFile>> FilesInAsync(RepositoryFolder folder, CancellationToken cancellationToken) => ReadAsync<IReadOnlyList<RepositoryFile>>(folder, async repository =>
    {
        var listed = await api.GetAsync(repository + "/items?scopePath=" + Item(folder.Path) + "&recursionLevel=OneLevel" + AzureDevOpsRevision.On(Descriptor, folder.Revision), cancellationToken).ConfigureAwait(false);
        return Missing(listed)
            ? []
            : [.. listed.SucceededBody().Path("value").Elements()
                .Where(entry => entry.Path("gitObjectType").AsText(string.Empty) == "blob")
                .Select(entry => new RepositoryFile(NameIn(entry.Path("path").AsText()), new RepositoryContent(new BlobId(entry.Path("objectId").AsText()), null)))];
    }, []);

    public Task<RepositoryText?> TextOfAsync(RepositoryFolder folder, RepositoryFile file, CancellationToken cancellationToken) => ReadAsync<RepositoryText?>(folder, async repository =>
    {
        var path = Item(folder.PathOf(file));
        var (answer, bytes) = await api.GetBytesAsync(repository + "/items?path=" + path + AzureDevOpsRevision.On(Descriptor, folder.Revision) + "&$format=octetStream", MostBytes, cancellationToken).ConfigureAwait(false);
        if (Missing(answer))
        {
            return null;
        }

        answer.SucceededBody();
        var commits = await api.GetAsync(repository + "/commits?searchCriteria.itemPath=" + path + AzureDevOpsRevision.On("searchCriteria.itemVersion", folder.Revision) + "&searchCriteria.$top=1", cancellationToken).ConfigureAwait(false);
        return ForgeFileTexts.Of(bytes, commits.SucceededBody().Path("value").Path(0).Path("committer").Path("date"));
    }, null);

    private static string Item(string path) => Uri.EscapeDataString("/" + path);

    private static string NameIn(string path) => path[(path.LastIndexOf('/') + 1)..];

    /// <summary>Whether Azure DevOps finds no such repository, folder, file or revision (400, 404).</summary>
    private static bool Missing(AzureDevOpsAnswer answer) => answer.Is(400) || answer.Is(404);

    private static async Task<T> ReadAsync<T>(RepositoryFolder folder, Func<string, Task<T>> exchange, T nothing)
    {
        try
        {
            return AzureDevOpsRepository.Of(folder.Repository) is { } repository ? await exchange(repository.Path()).ConfigureAwait(false) : nothing;
        }
        catch (AzureDevOpsUnreachableException unreachable)
        {
            throw new CatalogueRepositoryUnavailableException(unreachable);
        }
    }
}
