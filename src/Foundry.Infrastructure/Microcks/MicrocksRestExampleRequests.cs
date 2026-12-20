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
/// body (<c>content</c>), and the status and the body of its response (EP-001-S22). A pair without a name is left out.
/// </summary>
internal sealed class MicrocksRestExampleRequests : IMicrocksExampleRequestsGateway
{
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

    public async ValueTask<IReadOnlyList<ImportedExampleMessage>> RequestsOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        [.. (await MicrocksServiceMessages.OfAsync(reads, api, cancellationToken).ConfigureAwait(false)).Select(Message)];

    /// <summary>The request of a named request and response pair.</summary>
    private static ImportedExampleMessage Message(MicrocksMessagePair pair) => new(
        pair.Operation,
        pair.Name,
        ExampleRequestParameters.Of(MicrocksServiceMessages.Parameters(pair.Request).Select(parameter => new ExampleRequestParameter(parameter.Key, parameter.Value))),
        Headers(pair.Request),
        pair.Request.Path("content").AsText(string.Empty))
    {
        ResponseStatus = pair.Response.Path("status").AsText(string.Empty),
        ResponseBody = pair.Response.Path("content").AsText(string.Empty),
    };

    private static Dictionary<string, string> Headers(JsonTree request)
    {
        var declared = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (name, value) in MicrocksServiceMessages.Headers(request))
        {
            declared[name] = value;
        }

        return declared;
    }
}
