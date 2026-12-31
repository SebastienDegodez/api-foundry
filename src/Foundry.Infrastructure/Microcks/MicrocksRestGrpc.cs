using Foundry.Application.Design;
using Foundry.Application.Design.Published;
using Foundry.Domain.SharedKernel;
using Foundry.Toolkit.JsonTrees;

namespace Foundry.Infrastructure.Microcks;

/// <summary>
/// Reads, through Microcks' REST API and with reads only, a gRPC service version: the service of <c>GET /api/services/{name}:{version}</c>
/// (<c>404 Not Found</c> when Microcks does not hold it) names each method (<c>CreateRefund</c>), and says nothing of their streams. Its
/// resources (<c>GET /api/resources/service/{id}</c>) hold its contract: a <c>PROTOBUF_SCHEMA</c> for the file of the service and one for each
/// file it imports, all marked as the main artifact, the first alone without a <c>path</c>, and a <c>PROTOBUF_DESCRIPTOR</c>, what
/// <c>protoc</c> made of them all, in base 64.
/// </summary>
internal sealed class MicrocksRestGrpc(MicrocksReads reads) : IMicrocksGrpcGateway
{
    private const string Grpc = "GRPC";
    private const string Schema = "PROTOBUF_SCHEMA";
    private const string Descriptor = "PROTOBUF_DESCRIPTOR";

    public async ValueTask<PublishedGrpcService?> GrpcServiceOfAsync(ApiIdentity api, CancellationToken cancellationToken)
    {
        var service = await reads.GetOrNoneAsync("/api/services/" + Uri.EscapeDataString(api.Name.Value + ":" + api.Version.Value) + "?messages=false", cancellationToken).ConfigureAwait(false);
        if (service?.Path("type").AsText(string.Empty) != Grpc)
        {
            return null;
        }

        var resources = (await reads.GetAsync("/api/resources/service/" + Uri.EscapeDataString(service.Path("id").AsText()), cancellationToken).ConfigureAwait(false)).Elements().ToList();
        var schemas = resources.Where(resource => TypeOf(resource) == Schema).ToLookup(IsOfTheService, ContentOf);
        return new PublishedGrpcService([.. service.Path("operations").Elements().Select(operation => operation.Path("name").AsText(string.Empty)).Where(name => name.Length > 0)])
        {
            Proto = schemas[true].FirstOrDefault(),
            Descriptor = resources.Where(resource => TypeOf(resource) == Descriptor).Select(ContentOf).FirstOrDefault(),
            Imported = [.. schemas[false].OfType<string>()],
        };
    }

    private static string TypeOf(JsonTree resource) => resource.Path("type").AsText(string.Empty);

    private static bool IsOfTheService(JsonTree resource) => resource.Path("path").AsText(string.Empty).Length == 0;

    private static string? ContentOf(JsonTree resource) => resource.Path("content").AsText(string.Empty) is { Length: > 0 } content ? content : null;
}
