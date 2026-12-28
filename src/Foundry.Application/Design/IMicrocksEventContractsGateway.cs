using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Gateway: « By which contract does Microcks serve this Events API? » (FR-103). Reads only. Refuses with
/// <c>MicrocksUnavailableException</c> when Microcks does not answer.
/// </summary>
public interface IMicrocksEventContractsGateway
{
    /// <summary>The AsyncAPI document Microcks imported the API from; none when it holds none.</summary>
    ValueTask<ContractDocument?> EventContractOfAsync(ApiIdentity api, CancellationToken cancellationToken);
}
