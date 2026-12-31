using Foundry.Application.Design.Published;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>Port: the APIs imported into Microcks and their contracts (read only).</summary>
public interface IMicrocksContractsGateway
{
    /// <summary>Every imported API; refused with <see cref="MicrocksUnavailableException"/> when Microcks does not answer.</summary>
    ValueTask<IReadOnlyList<ImportedApi>> ImportedApisAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Every imported API the catalogue lists, each with its protocol: REST, Events (AsyncAPI) and GraphQL, never gRPC nor
    /// SOAP (FR-101); refused with <see cref="MicrocksUnavailableException"/> when Microcks does not answer.
    /// </summary>
    ValueTask<IReadOnlyList<ImportedApi>> ServedApisAsync(CancellationToken cancellationToken);

    /// <summary>The contract of this API; none when Microcks holds none; refused when it is not an OpenAPI contract.</summary>
    ValueTask<ContractDocument?> ContractOfAsync(ApiIdentity api, CancellationToken cancellationToken);

    /// <summary>
    /// The contract examples are generated from (E1.11): the OpenAPI one of a REST API or the AsyncAPI one of an Events API; none when
    /// Microcks holds none; refused when the API has another protocol's contract.
    /// </summary>
    ValueTask<ContractDocument?> ExampleContractOfAsync(ApiIdentity api, CancellationToken cancellationToken) => ContractOfAsync(api, cancellationToken);
}
