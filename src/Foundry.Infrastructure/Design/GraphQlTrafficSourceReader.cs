using Foundry.Application.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.GraphQl;

namespace Foundry.Infrastructure.Design;

/// <summary>Test design's <see cref="IGraphQlTrafficSources"/>: forwards each read to the port that serves it. Translates, owns no rule.</summary>
internal sealed class GraphQlTrafficSourceReader(IOwnedApis ownership, IMicrocksContractsGateway microcks, IContractReaderGateway reader) : IGraphQlTrafficSources
{
    public ValueTask<IReadOnlyList<OwnedApi>> ServedApisAsync(CancellationToken cancellationToken) => ownership.ServedAsync(cancellationToken);

    public ValueTask<ContractDocument?> SchemaOfAsync(ApiIdentity api, CancellationToken cancellationToken) => microcks.ExampleContractOfAsync(api, cancellationToken);

    public async ValueTask<GraphQlContract?> ReadAsync(ContractDocument document, CancellationToken cancellationToken)
    {
        try
        {
            return await reader.ExampleContractAsync(document, cancellationToken) as GraphQlContract;
        }
        // Whatever the document holds, one Foundry cannot read is left out: the other APIs keep their traffic.
        catch (Exception unreadable) when (unreadable is not OutOfMemoryException and not OperationCanceledException)
        {
            return null;
        }
    }

    public CallReading<AskedGraphQl> Asked(SentGraphQl sent) => GraphQlQueries.Read(sent);
}
