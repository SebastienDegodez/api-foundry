using Foundry.Application.Catalogue;
using Foundry.Application.Design.Published;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Forges;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// Adapter of <see cref="IAgentCardFilesGateway"/>: the files the importers of an API read in a repository an administrator bound, told by Test
/// design's published <see cref="IDesignOwnedApis"/>, give the places of its card, read on the forge of that repository. A forge Foundry has no access to gives no place.
/// </summary>
internal sealed class ForgeAgentCardFiles(IDesignOwnedApis owned, IReadOnlyDictionary<Forge, IRepositoryFilesForge> forges) : IAgentCardFilesGateway
{
    public async Task<ILookup<ApiIdentity, AgentCardPlace>> PlacesAsync(CancellationToken cancellationToken)
    {
        try
        {
            return (await owned.ServedAsync(cancellationToken).ConfigureAwait(false))
                .SelectMany(api => api.ContractFiles.Where(file => forges.ContainsKey(file.Repository.Forge)), (api, file) => (api.Api, Place: Beside(file)))
                .ToLookup(found => found.Api, found => found.Place);
        }
        catch (MicrocksUnavailableException unavailable)
        {
            throw new CatalogueMicrocksUnavailableException(unavailable);
        }
    }

    public Task<IReadOnlyList<RepositoryFile>> FilesInAsync(RepositoryFolder folder, CancellationToken cancellationToken) =>
        forges[folder.Repository.Forge].FilesInAsync(folder, cancellationToken);

    public Task<RepositoryText?> TextOfAsync(RepositoryFolder folder, RepositoryFile file, CancellationToken cancellationToken) =>
        forges[folder.Repository.Forge].TextOfAsync(folder, file, cancellationToken);

    private static AgentCardPlace Beside(PublishedContractFile contract)
    {
        var name = contract.Path.LastIndexOf('/') + 1;
        return new(new RepositoryFolder(contract.Repository, contract.Path[..Math.Max(0, name - 1)], contract.Revision), contract.Path[name..]);
    }
}
