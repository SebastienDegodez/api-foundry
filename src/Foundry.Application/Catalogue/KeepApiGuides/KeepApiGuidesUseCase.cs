using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="KeepApiGuidesCommand"/>, after <see cref="ProjectCatalogueUseCase"/> in the same pass: for each API of the
/// catalogue with a contract, the files of the folder of its guides are listed, and only those that changed are read
/// (<see cref="ApiGuides.ToRead"/>). An API without folder, or whose repository is no longer bound to a team, has no guide any more. One whose repository does not answer
/// keeps its last guides, the others are read, and the pass tells it at its end.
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
            try
            {
                await KeepAsync(api.Name, known.GetValueOrDefault(api), cancellationToken);
            }
            catch (CatalogueRepositoryUnavailableException unavailable)
            {
                failures.Add(new ApiGuidesNotReadException(api.Name, unavailable));
            }
        }

        if (failures.Count > 0)
        {
            throw new AggregateException(failures);
        }
    }

    private async Task KeepAsync(ApiName api, GuideFolder? folder, CancellationToken cancellationToken)
    {
        var kept = await guides.OfAsync(api, cancellationToken);
        var next = folder is null ? ApiGuides.None : await ReadAsync(folder, kept, cancellationToken);
        if (next != kept)
        {
            // The guides of an API are its one write: each API stands alone.
            await guides.WriteAsync(api, next, cancellationToken);
        }
    }

    private async Task<ApiGuides> ReadAsync(GuideFolder folder, ApiGuides kept, CancellationToken cancellationToken)
    {
        var files = await folders.FilesInAsync(folder, cancellationToken);
        var read = new List<ApiGuide>();
        foreach (var file in kept.ToRead(files))
        {
            if (await folders.TextOfAsync(folder, file, cancellationToken) is { } text)
            {
                read.Add(new ApiGuide(file, text));
            }
        }

        return kept.Following(files, read);
    }
}
