using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design.Published;

/// <summary>
/// Published query interface of Test design: the text of the AsyncAPI contract of an Events API, as Microcks holds it.
/// Implemented by <see cref="EventContractsOfDesign"/>.
/// </summary>
public interface IDesignEventContracts
{
    /// <summary>None when Microcks holds none. Refused with <c>MicrocksUnavailableException</c> when Microcks does not answer.</summary>
    ValueTask<PublishedImportedContractText?> ContractOfAsync(ApiIdentity api, CancellationToken cancellationToken);
}
