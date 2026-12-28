using Foundry.Application.Design.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// The implementation of <see cref="IDesignEventContracts"/>: the contract of an Events API, read through
/// <see cref="IMicrocksEventContractsGateway"/>. No entry point: the catalogue's adapter calls it through the interface, the
/// composition root registers it.
/// </summary>
public sealed class EventContractsOfDesign(IMicrocksEventContractsGateway microcks) : IDesignEventContracts
{
    public async ValueTask<PublishedImportedContractText?> ContractOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        await microcks.EventContractOfAsync(api, cancellationToken) is { } contract ? new PublishedImportedContractText(contract.Name, contract.Content) : null;
}
