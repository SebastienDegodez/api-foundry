using Foundry.Application.Catalogue;
using Foundry.Application.Design.Published;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Forges;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// Adapter of <see cref="IGuideFoldersGateway"/>: the file the importer of an API reads in a repository an administrator bound, told by
/// Test design's published <see cref="IDesignOwnedApis"/>, gives the folder of its guides, read on the forge of that repository
/// (<see cref="IGuideForge"/>). A forge Foundry has no access to gives no folder.
/// </summary>
internal sealed class ForgeGuideFolders(IDesignOwnedApis owned, IReadOnlyDictionary<Forge, IGuideForge> forges) : IGuideFoldersGateway
{
    /// <summary>The name of the folder, beside the contract of the API.</summary>
    internal const string Name = "guides";

    public async Task<IReadOnlyDictionary<ApiIdentity, GuideFolder>> FoldersAsync(CancellationToken cancellationToken)
    {
        try
        {
            return (await owned.ServedAsync(cancellationToken).ConfigureAwait(false))
                .Select(api => (api.Api, File: api.ContractFiles.FirstOrDefault(file => forges.ContainsKey(file.Repository.Forge))))
                .Where(found => found.File is not null)
                .DistinctBy(found => found.Api)
                .ToDictionary(found => found.Api, found => Beside(found.File!));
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
