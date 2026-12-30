using Foundry.Application.Design;
using Foundry.Application.Design.Published;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Toolkit.JsonTrees;

namespace Foundry.Infrastructure.Microcks;

/// <summary>
/// Reads, through Microcks' REST API and with reads only, the operations Microcks serves for a GraphQL API version: the service of
/// <c>GET /api/services/{name}:{version}</c> (<c>404 Not Found</c> when Microcks does not hold it) names each query and each
/// mutation (<c>film</c>) and gives its verb apart (<c>method</c>: <c>QUERY</c>, <c>MUTATION</c>). Microcks serves no subscription, and lists
/// none. Its schema is its <c>GRAPHQL_SCHEMA</c> resource, the main artifact first (<c>GET /api/resources/service/{id}</c>); its examples are the messages
/// Microcks adds to it with <c>?messages=true</c>, asked once as they may weigh much more (<see cref="MicrocksGraphQlMocks"/>).
/// </summary>
internal sealed class MicrocksRestGraphQl(MicrocksReads reads) : IMicrocksGraphQlGateway
{
    private const string GraphQl = "GRAPHQL";
    private const string Schema = "GRAPHQL_SCHEMA";

    public async ValueTask<IReadOnlyList<string>> GraphQlOperationsOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        await ServiceAsync(api, cancellationToken).ConfigureAwait(false) is { } service
            ? [.. service.Path("operations").Elements()
                .Select(operation => (Verb: operation.Path("method").AsText(string.Empty), Name: operation.Path("name").AsText(string.Empty)))
                .Where(operation => operation is { Verb.Length: > 0, Name.Length: > 0 })
                .Select(operation => operation.Verb + " " + operation.Name)]
            : [];

    public async ValueTask<ContractDocument?> GraphQlSchemaOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        await ServiceAsync(api, cancellationToken).ConfigureAwait(false) is { } service
        && (await reads.GetAsync("/api/resources/service/" + Uri.EscapeDataString(service.Path("id").AsText()), cancellationToken).ConfigureAwait(false)).Elements()
            .Where(resource => resource.Path("type").AsText() == Schema)
            .MaxBy(resource => resource.Path("mainArtifact").AsBoolean(false)) is { } contract
            ? new ContractDocument(contract.Path("name").AsText(), contract.Path("content").AsText())
            : null;

    public async ValueTask<IReadOnlyList<GraphQlOperationMock>?> GraphQlMocksOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        await HeldAsync(api, withMessages: true, cancellationToken).ConfigureAwait(false) is { } held && IsGraphQl(held.Path("service")) ? MicrocksGraphQlMocks.Of(held) : null;

    /// <summary>The service of the API, without its messages; none when Microcks holds no such GraphQL API.</summary>
    private async Task<JsonTree?> ServiceAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        await HeldAsync(api, withMessages: false, cancellationToken).ConfigureAwait(false) is { } service && IsGraphQl(service) ? service : null;

    /// <summary>The service of the API or, with its messages, both; none when Microcks holds no such API.</summary>
    private Task<JsonTree?> HeldAsync(ApiIdentity api, bool withMessages, CancellationToken cancellationToken) => reads.GetOrNoneAsync(
        "/api/services/" + Uri.EscapeDataString(api.Name.Value + ":" + api.Version.Value) + "?messages=" + (withMessages ? "true" : "false"), cancellationToken);

    private static bool IsGraphQl(JsonTree service) => service.Path("type").AsText(string.Empty) == GraphQl;
}
