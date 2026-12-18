using Foundry.Application.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.JsonTrees;

namespace Foundry.Infrastructure.Microcks;

/// <summary>
/// Reads, through Microcks' REST API and with reads only, the requests of the examples Microcks imported for an API version
/// (EP-001-S08): the Anti-Corruption Layer that turns the messages of its REST service
/// (<c>GET /api/services/{name}:{version}?messages=true</c>, <c>404 Not Found</c> when Microcks does not hold it) into
/// <see cref="ImportedExampleMessage"/>: by operation, the name of each request and response pair, the parameters of its
/// request (<c>queryParameters</c>, those of its path among them), its headers (several values joined by a comma) and its
/// body (<c>content</c>). A pair without a name is left out.
/// </summary>
internal sealed class MicrocksRestExampleRequests : IMicrocksExampleRequestsGateway
{
    private const string Rest = "REST";

    private readonly MicrocksReads reads;

    public MicrocksRestExampleRequests(Uri microcks, TimeSpan timeout, MicrocksServiceAccount serviceAccount)
        : this(new MicrocksReads(microcks, timeout, serviceAccount))
    {
    }

    /// <summary>Through these reads of Microcks.</summary>
    public MicrocksRestExampleRequests(MicrocksReads reads)
    {
        this.reads = reads;
    }

    public async ValueTask<IReadOnlyList<ImportedExampleMessage>> RequestsOfAsync(ApiIdentity api, CancellationToken cancellationToken)
    {
        var held = await reads.GetOrNoneAsync(
            "/api/services/" + Uri.EscapeDataString(api.Name.Value + ":" + api.Version.Value) + "?messages=true", cancellationToken).ConfigureAwait(false);
        return held is not null && held.Path("service").Path("type").AsText(string.Empty) == Rest
            ? [.. held.Path("messagesMap").Properties().SelectMany(operation => operation.Value.Elements().Select(pair => Message(operation.Key, pair))).OfType<ImportedExampleMessage>()]
            : [];
    }

    /// <summary>The request of a request and response pair; none without a name.</summary>
    private static ImportedExampleMessage? Message(string operation, JsonTree pair)
    {
        var request = pair.Path("request");
        var name = pair.Path("name").AsText(string.Empty) is { Length: > 0 } own ? own : request.Path("name").AsText(string.Empty);
        return name.Length == 0
            ? null
            : new ImportedExampleMessage(
                operation,
                name,
                ExampleRequestParameters.Of(request.Path("queryParameters").Elements()
                    .Select(parameter => new ExampleRequestParameter(parameter.Path("name").AsText(string.Empty), parameter.Path("value").AsText(string.Empty)))
                    .Where(parameter => parameter.Name.Length > 0)),
                Headers(request.Path("headers")),
                request.Path("content").AsText(string.Empty));
    }

    private static Dictionary<string, string> Headers(JsonTree headers)
    {
        var declared = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var header in headers.Elements().Where(header => header.Path("name").AsText(string.Empty).Length > 0))
        {
            declared[header.Path("name").AsText()] = string.Join(", ", header.Path("values").Elements().Select(value => value.AsText(string.Empty)));
        }

        return declared;
    }
}
