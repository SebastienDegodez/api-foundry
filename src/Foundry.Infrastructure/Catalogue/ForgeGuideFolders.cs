using Foundry.Application.Catalogue;
using Foundry.Application.Design.Published;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Forges;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// Adapter of <see cref="IGuideFoldersGateway"/>: the files the importers of an API read in a repository an administrator bound, told by
/// Test design's published <see cref="IDesignOwnedApis"/>, give the folders of its guides, read on the forge of that repository
/// (<see cref="IGuideForge"/>). A forge Foundry has no access to gives no folder.
/// </summary>
internal sealed class ForgeGuideFolders(IDesignOwnedApis owned, IReadOnlyDictionary<Forge, IGuideForge> forges) : IGuideFoldersGateway
{
    /// <summary>The name of the folder, beside the contract of the API.</summary>
    internal const string Name = "guides";

    public async Task<ILookup<ApiIdentity, GuideFolder>> FoldersAsync(CancellationToken cancellationToken)
    {
        try
        {
            return (await owned.ServedAsync(cancellationToken).ConfigureAwait(false))
                .SelectMany(api => api.ContractFiles.Where(file => forges.ContainsKey(file.Repository.Forge)), (api, file) => (api.Api, Folder: Beside(file)))
                .ToLookup(found => found.Api, found => found.Folder);
        }
        catch (MicrocksUnavailableException unavailable)
        {
            throw new CatalogueMicrocksUnavailableException(unavailable);
        }
    }

    public Task<IReadOnlyList<GuideFile>> FilesInAsync(GuideFolder folder, CancellationToken cancellationToken) =>
        forges[folder.Repository.Forge].FilesInAsync(folder, cancellationToken);

    public Task<GuideText?> TextOfAsync(GuideFolder folder, GuideFile file, CancellationToken cancellationToken) =>
        forges[folder.Repository.Forge].TextOfAsync(folder, file, cancellationToken);

    private static GuideFolder Beside(PublishedContractFile contract) =>
        new(contract.Repository, contract.Path[..(contract.Path.LastIndexOf('/') + 1)] + Name, contract.Revision);
}
