using Foundry.Application.Shared.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.MicrocksContracts;

/// <summary>
/// In-memory double of the Microcks gateway: the APIs a scenario imported, or no answer at all once the scenario stops
/// Microcks. The real connector is proven against a Microcks in a container by the integration tests (§11 Tests).
/// </summary>
internal sealed class InMemoryMicrocks : IMicrocksContractsGateway
{
    public ValueTask<ContractDocument?> ContractOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        ValueTask.FromResult<ContractDocument?>(ContractOf(api));

    public ValueTask<IReadOnlyList<ImportedApi>> ImportedApisAsync(CancellationToken cancellationToken) =>
        ValueTask.FromResult<IReadOnlyList<ImportedApi>>(ImportedApis());

    public ValueTask<IReadOnlyList<ImportedApi>> ServedApisAsync(CancellationToken cancellationToken) =>
        ValueTask.FromResult<IReadOnlyList<ImportedApi>>(ServedApis());

    private readonly OrderedDictionary<ApiIdentity, ContractDocument> imported = [];
    private bool stopped;

    public void ImportApi(ApiIdentity api, ContractDocument contract) => imported[api] = contract;

    public void Stop() => stopped = true;

    /// <summary>Its REST APIs: the double serves no Events nor GraphQL API.</summary>
    public IReadOnlyList<ImportedApi> ServedApis() => ImportedApis();

    public IReadOnlyList<ImportedApi> ImportedApis()
    {
        AnswerIfRunning();
        return [.. imported.Keys.Select(ImportedApi.Of)];
    }

    public ContractDocument? ContractOf(ApiIdentity api)
    {
        AnswerIfRunning();
        return imported.GetValueOrDefault(api);
    }

    private void AnswerIfRunning()
    {
        if (stopped)
        {
            throw new MicrocksUnavailableException();
        }
    }
}
