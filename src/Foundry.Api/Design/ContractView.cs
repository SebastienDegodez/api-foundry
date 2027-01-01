using Foundry.Application.Design;
using Foundry.Domain.Design;

namespace Foundry.Api.Design;

/// <summary>A loaded contract as JSON: API name, version, operation keys, and whether they are messages (AsyncAPI), the queries and mutations of a GraphQL schema or the methods of a gRPC service instead of calls.</summary>
internal sealed record ContractView(string ApiName, string ApiVersion, IReadOnlyList<string> Operations, bool Events, bool GraphQl, bool Grpc)
{
    public static ContractView Of(ContractOverviewViewModel overview) =>
        new(overview.ApiName, overview.ApiVersion, [.. overview.Operations.Select(operation => operation.Value)], overview.Kind == ContractKind.Events, overview.Kind == ContractKind.GraphQl, overview.Kind == ContractKind.Grpc);
}
