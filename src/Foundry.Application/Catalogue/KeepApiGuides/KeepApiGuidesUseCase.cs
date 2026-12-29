using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="KeepApiGuidesCommand"/>, after <see cref="ProjectCatalogueUseCase"/> in the same pass: for each API of the
/// catalogue with a contract, the files of the folder of its guides are listed, and only those that changed are read
/// (<see cref="ApiGuides.ToRead"/>). An API without folder, or whose repository is no longer bound to a team, has no guide any more. One whose repository does not answer
/// keeps its last guides, and those read before it stopped; the others are read, and the pass tells it at its end. The other APIs of the
/// folder are kept with the guides.
/// </summary>
public sealed class KeepApiGuidesUseCase(ICatalogueStoreGateway catalogue, IGuideFoldersGateway folders, IApiGuidesStoreGateway guides)
{
    public async Task HandleAsync(KeepApiGuidesCommand command, CancellationToken cancellationToken)
    {
        if (await catalogue.ReadAsync(cancellationToken) is not { } last)
        {
            return;
        }

        var known = await folders.FoldersAsync(cancellationToken);
        var failures = new List<Exception>();
        foreach (var api in last.Entries.Where(entry => entry.Proposal is null).Select(entry => entry.Api.Identity))
        {
            if (await KeepAsync(api, known, last.Entries, cancellationToken) is { } unavailable)
            {
                failures.Add(new ApiGuidesNotReadException(api.Name, unavailable));
            }
        }

        if (failures.Count > 0)
        {
            throw new AggregateException(failures);
        }
    }

    /// <summary>Keeps the guides of this API, and gives what stopped their reading; none when they were read whole.</summary>
    private async Task<CatalogueRepositoryUnavailableException?> KeepAsync(ApiIdentity api, ILookup<ApiIdentity, RepositoryFolder> known, CatalogueEntries entries, CancellationToken cancellationToken)
    {
        var kept = await guides.OfAsync(api.Name, cancellationToken);
        var folder = known[api].FirstOrDefault();
        var (next, stopped) = folder is null ? (ApiGuides.None, null) : await ReadAsync(folder, kept.Guides, cancellationToken);
        var shared = new FolderGuides(next, [.. OthersIn(folder, known, kept.SharedWith, entries).Where(name => name != api.Name).OrderBy(name => name.Value, StringComparer.Ordinal)]);
        if (shared != kept)
        {
            // The guides of an API are its one write: each API stands alone.
            await guides.WriteAsync(api.Name, shared, cancellationToken);
        }

        return stopped;
    }

    /// <summary>
    /// The other APIs with a contract beside this folder, by name, whatever the version or the branch. One kept before that the catalogue still
    /// holds stays while no importer names its contract: Microcks forgets it from an import to the next one that succeeds.
    /// </summary>
    private static IEnumerable<ApiName> OthersIn(RepositoryFolder? folder, ILookup<ApiIdentity, RepositoryFolder> known, IEnumerable<ApiName> before, CatalogueEntries entries)
    {
        var imported = known.Select(api => api.Key.Name).ToHashSet();
        var beside = known.Where(api => api.Any(other => other.IsThatOf(folder))).Select(api => api.Key.Name);
        return beside.Union(before.Where(name => entries.Holds(name) && !imported.Contains(name)));
    }

    private async Task<(ApiGuides Guides, CatalogueRepositoryUnavailableException? Stopped)> ReadAsync(RepositoryFolder folder, ApiGuides kept, CancellationToken cancellationToken)
    {
        IReadOnlyList<RepositoryFile> files;
        try
        {
            files = await folders.FilesInAsync(folder, cancellationToken);
        }
        catch (CatalogueRepositoryUnavailableException unavailable)
        {
            return (kept, unavailable);
        }

        var (read, stopped) = await TextsAsync(folder, kept.ToRead(files), cancellationToken);
        return (kept.Following(files, read), stopped);
    }

    /// <summary>The guides of these files, up to the first the repository did not answer for.</summary>
    private async Task<(IReadOnlyList<ApiGuide> Read, CatalogueRepositoryUnavailableException? Stopped)> TextsAsync(RepositoryFolder folder, IReadOnlyList<RepositoryFile> files, CancellationToken cancellationToken)
    {
        var read = new List<ApiGuide>();
        try
        {
            foreach (var file in files)
            {
                if (await folders.TextOfAsync(folder, file, cancellationToken) is { } text)
                {
                    read.Add(new ApiGuide(file, text));
                }
            }
        }
        catch (CatalogueRepositoryUnavailableException unavailable)
        {
            return (read, unavailable);
        }

        return (read, null);
    }
}
