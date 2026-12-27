using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Gateway: « Which operations does Microcks serve for this Events API, and by which contract? » (EP-001-S24, FR-103). Reads only. Each
/// operation as Microcks names it, its direction then its channel (<c>SUBSCRIBE orders/created</c>), in Microcks' order;
/// none when Microcks holds no such Events API. Refuses with <c>MicrocksUnavailableException</c> when Microcks does not
/// answer.
/// </summary>
public interface IMicrocksEventOperationsGateway
{
    ValueTask<IReadOnlyList<string>> EventOperationsOfAsync(ApiIdentity api, CancellationToken cancellationToken);

    /// <summary>The AsyncAPI document Microcks imported the API from; none when it holds none.</summary>
    ValueTask<ContractDocument?> EventContractOfAsync(ApiIdentity api, CancellationToken cancellationToken);
}
