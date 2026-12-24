using Foundry.Domain.ClientGeneration;

namespace Foundry.Application.ClientGeneration;

/// <summary>
/// Port (EP-007): the contracts the Foundry instance imported for an SDK, asked with the identity of the caller, a person or the
/// CI of the SDK repository. Its refusals pass as they are.
/// </summary>
public interface IImportedSdkContractsGateway
{
    /// <summary>The last one, refused with <see cref="SdkContractNotImportedException"/> before the first; or the one of this reference.</summary>
    Task<SdkContractViewModel> DescribedAsync(SdkTarget target, ContractReference? reference, CancellationToken cancellationToken);

    /// <summary>Its text, whose only server is its mock.</summary>
    Task<SdkContract> ContractAsync(SdkTarget target, SdkContractViewModel described, CancellationToken cancellationToken);
}
