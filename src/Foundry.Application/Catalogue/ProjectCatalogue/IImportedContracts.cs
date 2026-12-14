using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Port of the comparison of proposed versions (FR-301): the contract Microcks holds of the version in force of an API,
/// as Test design publishes it, read unchanged. Refused with <c>ImportedApiNotFoundException</c> when Microcks holds no
/// such API, with <c>ContractNotSupportedException</c> when it holds no OpenAPI contract of it. Owned by the catalogue:
/// the adapter asks the published use case.
/// </summary>
public interface IImportedContracts
{
    ValueTask<ContractDocument> InForceAsync(ApiIdentity api, CancellationToken cancellationToken);
}
