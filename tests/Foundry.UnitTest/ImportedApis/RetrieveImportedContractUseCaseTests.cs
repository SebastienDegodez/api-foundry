using Foundry.Application.ImportedApis;
using Foundry.Application.Shared.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.ImportedApis;

/// <summary>The contract of an API Microcks imported is read unchanged (E1.1); Microcks holding no such API is refused.</summary>
public sealed class RetrieveImportedContractUseCaseTests
{
    private static readonly ApiIdentity Order = ApiIdentity.Of("Order API", "1.3");

    private sealed class Microcks(ApiIdentity held, ContractDocument? document) : IMicrocksContractsGateway
    {
        public ValueTask<ContractDocument?> ContractOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
            ValueTask.FromResult<ContractDocument?>(ContractOf(api));

        public ValueTask<IReadOnlyList<ImportedApi>> ImportedApisAsync(CancellationToken cancellationToken) =>
            ValueTask.FromResult<IReadOnlyList<ImportedApi>>(ImportedApis());

        public ValueTask<IReadOnlyList<ImportedApi>> ServedApisAsync(CancellationToken cancellationToken) =>
            ValueTask.FromResult<IReadOnlyList<ImportedApi>>(ServedApis());

        /// <summary>Its REST APIs: the double serves no Events nor GraphQL API.</summary>
        public IReadOnlyList<ImportedApi> ServedApis() => ImportedApis();

        public IReadOnlyList<ImportedApi> ImportedApis() => [];

        public ContractDocument? ContractOf(ApiIdentity api) => api == held ? document : null;
    }

    private sealed class Unavailable : IMicrocksContractsGateway
    {
        public ValueTask<ContractDocument?> ContractOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
            ValueTask.FromResult<ContractDocument?>(ContractOf(api));

        public ValueTask<IReadOnlyList<ImportedApi>> ImportedApisAsync(CancellationToken cancellationToken) =>
            ValueTask.FromResult<IReadOnlyList<ImportedApi>>(ImportedApis());

        public ValueTask<IReadOnlyList<ImportedApi>> ServedApisAsync(CancellationToken cancellationToken) =>
            ValueTask.FromResult<IReadOnlyList<ImportedApi>>(ServedApis());

        /// <summary>Its REST APIs: the double serves no Events nor GraphQL API.</summary>
        public IReadOnlyList<ImportedApi> ServedApis() => ImportedApis();

        public IReadOnlyList<ImportedApi> ImportedApis() => throw new MicrocksUnavailableException();

        public ContractDocument? ContractOf(ApiIdentity api) => throw new MicrocksUnavailableException();
    }
}
