using Foundry.Application.Catalogue;
using Foundry.Application.Design.Published;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Forges;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// Adapter of <see cref="IAgentCardFilesGateway"/>: the file the importer of an API reads in a repository an administrator bound, told by Test
/// design's published <see cref="IDesignOwnedApis"/>, gives the folder of its card, read on the forge of that repository. A folder is shared
/// when several APIs have their contract there, whatever their versions and the branch each is read on. A forge Foundry has no access to gives no place.
/// </summary>
internal sealed class ForgeAgentCardFiles(IDesignOwnedApis owned, IReadOnlyDictionary<Forge, IRepositoryFilesForge> forges) : IAgentCardFilesGateway
{
    public async Task<IReadOnlyDictionary<ApiIdentity, AgentCardPlace>> PlacesAsync(CancellationToken cancellationToken)
    {
        try
        {
            var contracts = BesideContracts.Of(await owned.ServedAsync(cancellationToken).ConfigureAwait(false), forges.ContainsKey);
            var sharing = contracts.GroupBy(contract => SharedBy(contract.Value), contract => contract.Key.Name).ToDictionary(folder => folder.Key, folder => folder.Distinct().Count());
            return contracts.ToDictionary(contract => contract.Key, contract => PlaceOf(contract.Value, sharing[SharedBy(contract.Value)] > 1));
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

    private static AgentCardPlace PlaceOf(PublishedContractFile contract, bool shared) =>
        new(FolderOf(contract), new AgentCardName(contract.Path[(contract.Path.LastIndexOf('/') + 1)..], shared));

    /// <summary>The folder whatever its revision: one importer may name the branch that another leaves unsaid.</summary>
    private static RepositoryFolder SharedBy(PublishedContractFile contract) => FolderOf(contract) with { Revision = null };

    private static RepositoryFolder FolderOf(PublishedContractFile contract) =>
        new(contract.Repository, contract.Path[..Math.Max(0, contract.Path.LastIndexOf('/'))], contract.Revision);
}
