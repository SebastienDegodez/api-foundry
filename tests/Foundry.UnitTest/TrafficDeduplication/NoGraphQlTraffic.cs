using Foundry.Application.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.TrafficDeduplication;

/// <summary>A Microcks that serves no GraphQL API: the scenarios of the REST traffic.</summary>
internal sealed class NoGraphQlTraffic : IGraphQlTrafficSources
{
    public ValueTask<IReadOnlyList<OwnedApi>> ServedApisAsync(CancellationToken cancellationToken) => new([]);

    public ValueTask<ContractDocument?> SchemaOfAsync(ApiIdentity api, CancellationToken cancellationToken) => throw new InvalidOperationException("no API is served");

    public ValueTask<GraphQlContract?> ReadAsync(ContractDocument document, CancellationToken cancellationToken) => new((GraphQlContract?)null);

    public CallReading<AskedGraphQl> Asked(SentGraphQl sent) => throw new InvalidOperationException("no call reaches a GraphQL API");
}
