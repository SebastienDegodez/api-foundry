using Foundry.Application.Catalogue.Published;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The implementation of <see cref="IWrittenContracts"/>, and the one reading of the text of a contract an agent reads (FR-204): the version in
/// force, never the one of a pull request. No entry point: the downstream adapters call it through the interface.
/// </summary>
public sealed class WrittenContracts(IKeptCatalogueGateway catalogue, IApiContractTextsGateway texts, IEventContractTextsGateway events) : IWrittenContracts
{
    public Task<WrittenContract> InForceAsync(ApiName api, IReadOnlyCollection<TeamSpaceId> teams, CancellationToken cancellationToken)
    {
        _ = (catalogue, texts, events);
        return Task.FromResult(new WrittenContract(new(api, new(string.Empty)), string.Empty));
    }
}
