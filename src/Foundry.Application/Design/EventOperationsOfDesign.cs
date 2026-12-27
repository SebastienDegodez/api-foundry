using Foundry.Application.Design.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// The implementation of <see cref="IDesignEventOperations"/>: the contract of an Events API and the operations Microcks serves for it, read
/// through <see cref="IMicrocksEventOperationsGateway"/>. No entry point: the catalogue's adapter calls it through the
/// interface, the composition root registers it.
/// </summary>
public sealed class EventOperationsOfDesign(IMicrocksEventOperationsGateway microcks) : IDesignEventOperations
{
    public ValueTask<IReadOnlyList<string>> OperationsOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        microcks.EventOperationsOfAsync(api, cancellationToken);

    public async ValueTask<PublishedImportedContractText?> ContractOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        await microcks.EventContractOfAsync(api, cancellationToken) is { } contract ? new PublishedImportedContractText(contract.Name, contract.Content) : null;
}
