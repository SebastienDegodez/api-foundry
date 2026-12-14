using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.ContractAudits;

/// <summary>
/// Port: the text of the contract Microcks holds for an imported API, none when it holds none (EP-001-S03). Contract audits
/// read no source themselves: the composition root answers it through Test design's published query
/// <c>IDesignImportedContractTexts</c>, whose answer the adapter translates into <see cref="ContractText"/>.
/// Synchronous while its callers are: the adapter reads Microcks in the same thread.
/// </summary>
public interface IImportedContractTexts
{
    /// <summary>Refused with <c>MicrocksUnavailableException</c> when Microcks does not answer.</summary>
    ContractText? TextOf(ApiIdentity api);

    /// <summary>The async twin of <see cref="TextOf"/>: the same text, read without blocking; refused likewise.</summary>
    ValueTask<ContractText?> TextOfAsync(ApiIdentity api, CancellationToken cancellationToken);
}
