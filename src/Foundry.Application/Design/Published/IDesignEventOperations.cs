using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design.Published;

/// <summary>
/// Published query interface of Test design (EP-001-S24): the contract of an Events API and the operations Microcks serves for it, each named by
/// its direction then its channel (<c>SUBSCRIBE orders/created</c>); none when Microcks holds no such API. Implemented by
/// <see cref="EventOperationsOfDesign"/>.
/// </summary>
public interface IDesignEventOperations
{
    /// <summary>Refused with <c>MicrocksUnavailableException</c> when Microcks does not answer.</summary>
    ValueTask<IReadOnlyList<string>> OperationsOfAsync(ApiIdentity api, CancellationToken cancellationToken);

    /// <summary>The text of the AsyncAPI contract Microcks holds for it; none when it holds none. Refused as the operations are.</summary>
    ValueTask<PublishedImportedContractText?> ContractOfAsync(ApiIdentity api, CancellationToken cancellationToken);
}
