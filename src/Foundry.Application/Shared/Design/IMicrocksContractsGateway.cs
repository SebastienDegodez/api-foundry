using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.Design;

/// <summary>Port: the APIs imported into Microcks and their contracts (read only).</summary>
public interface IMicrocksContractsGateway
{
    /// <summary>Every imported API; refused with <see cref="MicrocksUnavailableException"/> when Microcks does not answer.</summary>
    IReadOnlyList<ImportedApi> ImportedApis();

    /// <summary>
    /// Every imported API the catalogue lists, each with its protocol: REST, Events (AsyncAPI) and GraphQL, never gRPC nor
    /// SOAP (FR-101); refused with <see cref="MicrocksUnavailableException"/> when Microcks does not answer.
    /// </summary>
    IReadOnlyList<ImportedApi> ServedApis();

    /// <summary>The contract of this API; none when Microcks holds none; refused when it is not an OpenAPI contract.</summary>
    ContractDocument? ContractOf(ApiIdentity api);

    /// <summary>The async twin of <see cref="ImportedApis"/>: the same APIs, read without blocking.</summary>
    ValueTask<IReadOnlyList<ImportedApi>> ImportedApisAsync(CancellationToken cancellationToken);

    /// <summary>The async twin of <see cref="ServedApis"/>: the same APIs with their protocol, read without blocking.</summary>
    ValueTask<IReadOnlyList<ImportedApi>> ServedApisAsync(CancellationToken cancellationToken);

    /// <summary>The async twin of <see cref="ContractOf"/>: the same contract, read without blocking.</summary>
    ValueTask<ContractDocument?> ContractOfAsync(ApiIdentity api, CancellationToken cancellationToken);
}
