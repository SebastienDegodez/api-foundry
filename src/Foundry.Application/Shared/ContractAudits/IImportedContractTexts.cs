using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.ContractAudits;

/// <summary>
/// Port: the text of the contract Microcks holds for an imported API, none when it holds none (EP-001-S03). Contract audits
/// read no source themselves: the composition root answers it through Test design's published query
/// <c>IDesignImportedContractTexts</c>, whose answer the adapter translates into <see cref="ContractText"/>.
/// </summary>
public interface IImportedContractTexts
{
    /// <summary>Refused with <see cref="ImportedContractsUnavailableException"/> when Microcks does not answer, with <see cref="ImportedContractNotSupportedException"/> when it holds no OpenAPI contract.</summary>
    ValueTask<ContractText?> TextOfAsync(ApiIdentity api, CancellationToken cancellationToken);
}
