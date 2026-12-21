using Foundry.Application.Catalogue.Published;
using Foundry.Application.ClientGeneration;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// The port <see cref="ISdkInitialisationSources"/> of the initialisation of an SDK repository (EP-007), forwarding: the owner
/// team and the contract in force of the API through the catalogue's published query <see cref="IOwnedContracts"/>, the
/// Kiota Foundry pins (<see cref="IPinnedClientGenerator"/>) and the version of the Kiota the instance runs. Decides nothing.
/// </summary>
internal sealed class CatalogueSdkSources(IOwnedContracts contracts, IPinnedClientGenerator pinned, IInstalledClientGeneratorGateway installed) : ISdkInitialisationSources
{
    public Task<TeamSpaceId?> OwnerTeamOfAsync(ApiName api, IReadOnlyCollection<TeamSpaceId> teams, CancellationToken cancellationToken) =>
        contracts.OwnerTeamOfAsync(api, teams, cancellationToken);

    public async Task<ServedClientContract> ContractOfAsync(ApiName api, IReadOnlyCollection<TeamSpaceId> teams, CancellationToken cancellationToken)
    {
        var contract = await contracts.ContractInForceAsync(api, teams, cancellationToken).ConfigureAwait(false);
        return new ServedClientContract(contract.Api, contract.Content);
    }

    public PinnedGenerator Generator() => pinned.Generator();

    public Task<GeneratorVersion?> InstalledAsync(CancellationToken cancellationToken) => installed.VersionAsync(cancellationToken);
}
