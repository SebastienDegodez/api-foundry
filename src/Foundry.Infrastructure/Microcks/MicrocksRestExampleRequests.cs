using Foundry.Application.Design;
using Foundry.Application.Design.Published;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.JsonTrees;

namespace Foundry.Infrastructure.Microcks;

/// <summary>
/// Reads, through Microcks' REST API and with reads only (FR-104, EP-001-S08), the request of each example Microcks imported
/// for an API version: the Anti-Corruption Layer that turns the messages of a REST service, read by name and version
/// (<c>GET /api/services/{name}:{version}?messages=true</c>; <c>404 Not Found</c> when Microcks does not hold it), into
/// <see cref="PublishedExampleRequest"/> values: by operation, the name of each request and response pair, the parameters of
/// its request (Microcks lists those of the path and of the query string together), its headers, the values of each joined,
/// and its body. A service of another type than REST holds none.
/// </summary>
internal sealed class MicrocksRestExampleRequests : IMicrocksExampleRequestsGateway
{
    private const string Rest = "REST";
    private const string Joined = ", ";

    private readonly MicrocksReads reads;

    public MicrocksRestExampleRequests(Uri microcks, TimeSpan timeout, MicrocksServiceAccount serviceAccount)
    {
        reads = new MicrocksReads(microcks, timeout, serviceAccount);
    }

    public async ValueTask<IReadOnlyList<PublishedExampleRequest>> RequestsOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        await reads.GetOrNoneAsync(ServicePath(api), cancellationToken).ConfigureAwait(false) is { } held && held.Path("service").Path("type").AsText(string.Empty) == Rest
            ? [.. Requests(held)]
            : [];

    private static string ServicePath(ApiIdentity api) =>
        "/api/services/" + Uri.EscapeDataString(api.Name.Value + ":" + api.Version.Value) + "?messages=true";

    /// <summary>The request of each named pair of the messages of the service, by operation.</summary>
    private static IEnumerable<PublishedExampleRequest> Requests(JsonTree service) =>
        service.Path("messagesMap").Properties().SelectMany(operation => operation.Value.Elements()
            .Where(pair => NameOf(pair).Length > 0)
            .Select(pair => Request(operation.Key, NameOf(pair), pair.Path("request"))));

    private static PublishedExampleRequest Request(string operation, string example, JsonTree request) => new(
        operation,
        example,
        [.. request.Path("queryParameters").Elements().Select(parameter => new PublishedRequestPart(parameter.Path("name").AsText(string.Empty), parameter.Path("value").AsText(string.Empty)))],
        [.. request.Path("headers").Elements().Select(header => new PublishedRequestPart(
            header.Path("name").AsText(string.Empty), string.Join(Joined, header.Path("values").Elements().Select(value => value.AsText(string.Empty)))))],
        request.Path("content").AsText(string.Empty) is { Length: > 0 } content ? content : null);

    /// <summary>The name of a request and response pair: its own, else its request's.</summary>
    private static string NameOf(JsonTree pair) =>
        pair.Path("name").AsText(string.Empty) is { Length: > 0 } name ? name : pair.Path("request").Path("name").AsText(string.Empty);
}
