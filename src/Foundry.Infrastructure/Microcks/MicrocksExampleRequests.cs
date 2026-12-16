using Foundry.Application.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.JsonTrees;

namespace Foundry.Infrastructure.Microcks;

/// <summary>
/// Reads, through Microcks' REST API and with reads only (FR-104, FR-105, EP-001-S08), the request of each example Microcks
/// imported for an API version: the Anti-Corruption Layer that turns the messages of a REST service, read by name and version
/// (<c>GET /api/services/{name}:{version}?messages=true</c>, <c>404 Not Found</c> when Microcks does not hold it), into
/// <see cref="MicrocksExampleRequest"/> values: by operation, the name of each request and response pair, its parameters
/// (<c>queryParameters</c>, those of the path and of the query), its headers, each with its values joined by a comma, and its
/// content, the body as text.
/// </summary>
internal sealed class MicrocksExampleRequests : IMicrocksExampleRequestsGateway
{
    private const string Rest = "REST";

    private readonly MicrocksReads reads;

    public MicrocksExampleRequests(Uri microcks, TimeSpan timeout, MicrocksServiceAccount serviceAccount)
    {
        reads = new MicrocksReads(microcks, timeout, serviceAccount);
    }

    public async ValueTask<IReadOnlyList<MicrocksExampleRequest>> RequestsOfAsync(ApiIdentity api, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(api);
        var held = await reads.GetOrNoneAsync(
            "/api/services/" + Uri.EscapeDataString(api.Name.Value + ":" + api.Version.Value) + "?messages=true", cancellationToken).ConfigureAwait(false);
        return held is not null && held.Path("service").Path("type").AsText(string.Empty) == Rest ? [.. RequestsIn(held)] : [];
    }

    /// <summary>The request of each named request and response pair of the messages of a service, by operation.</summary>
    private static IEnumerable<MicrocksExampleRequest> RequestsIn(JsonTree service) =>
        service.Path("messagesMap").Properties().SelectMany(operation => operation.Value.Elements()
            .Select(pair => (Name: NameOf(pair), Request: pair.Path("request")))
            .Where(pair => pair.Name.Length > 0)
            .Select(pair => new MicrocksExampleRequest(new OperationKey(operation.Key), pair.Name, ParametersOf(pair.Request), HeadersOf(pair.Request),
                pair.Request.Path("content").AsText(string.Empty))));

    /// <summary>The name of a request and response pair: its own, else its request's.</summary>
    private static string NameOf(JsonTree pair) =>
        pair.Path("name").AsText(string.Empty) is { Length: > 0 } name ? name : pair.Path("request").Path("name").AsText(string.Empty);

    private static List<KeyValuePair<string, string>> ParametersOf(JsonTree request) =>
    [
        .. request.Path("queryParameters").Elements()
            .Select(parameter => KeyValuePair.Create(parameter.Path("name").AsText(string.Empty), parameter.Path("value").AsText(string.Empty)))
            .Where(parameter => parameter.Key.Length > 0),
    ];

    private static Dictionary<string, string> HeadersOf(JsonTree request) =>
        request.Path("headers").Elements()
            .Select(header => KeyValuePair.Create(header.Path("name").AsText(string.Empty), string.Join(", ", header.Path("values").Elements().Select(value => value.AsText(string.Empty)))))
            .Where(header => header.Key.Length > 0)
            .DistinctBy(header => header.Key, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(StringComparer.OrdinalIgnoreCase);
}
