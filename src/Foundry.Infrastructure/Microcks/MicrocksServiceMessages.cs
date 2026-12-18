using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.JsonTrees;

namespace Foundry.Infrastructure.Microcks;

/// <summary>
/// The request and response pairs Microcks imported for a REST API version, read with
/// <c>GET /api/services/{name}:{version}?messages=true</c> (<c>404 Not Found</c> when Microcks does not hold it): by
/// operation (<c>POST /refunds</c>), each named pair of its <c>messagesMap</c>, its name the pair's own or its request's. A
/// pair without a name and a service that is not REST give none. Shared by the readers of the examples' requests
/// (EP-001-S08) and of the examples a replay writes again (EP-003-S03).
/// </summary>
internal static class MicrocksServiceMessages
{
    private const string Rest = "REST";

    /// <summary>The named pairs Microcks holds for this version; none when it does not hold it.</summary>
    public static async Task<IReadOnlyList<MicrocksMessagePair>> OfAsync(MicrocksReads reads, ApiIdentity api, CancellationToken cancellationToken)
    {
        var held = await reads.GetOrNoneAsync(
            "/api/services/" + Uri.EscapeDataString(api.Name.Value + ":" + api.Version.Value) + "?messages=true", cancellationToken).ConfigureAwait(false);
        return held is not null && held.Path("service").Path("type").AsText(string.Empty) == Rest
            ? [.. held.Path("messagesMap").Properties().SelectMany(operation => operation.Value.Elements().Select(pair => Pair(operation.Key, pair))).OfType<MicrocksMessagePair>()]
            : [];
    }

    /// <summary>The parameters of a request (<c>queryParameters</c>, those of its path among them) by name, in their order; one without a name left out.</summary>
    public static IEnumerable<KeyValuePair<string, string>> Parameters(JsonTree request) =>
        request.Path("queryParameters").Elements()
            .Select(parameter => KeyValuePair.Create(parameter.Path("name").AsText(string.Empty), parameter.Path("value").AsText(string.Empty)))
            .Where(parameter => parameter.Key.Length > 0);

    /// <summary>The headers of a message by name, in their order, several values joined by a comma; one without a name left out.</summary>
    public static IEnumerable<KeyValuePair<string, string>> Headers(JsonTree message) =>
        message.Path("headers").Elements()
            .Where(header => header.Path("name").AsText(string.Empty).Length > 0)
            .Select(header => KeyValuePair.Create(header.Path("name").AsText(), string.Join(", ", header.Path("values").Elements().Select(value => value.AsText(string.Empty)))));

    private static MicrocksMessagePair? Pair(string operation, JsonTree pair)
    {
        var request = pair.Path("request");
        var name = pair.Path("name").AsText(string.Empty) is { Length: > 0 } own ? own : request.Path("name").AsText(string.Empty);
        return name.Length == 0 ? null : new MicrocksMessagePair(operation, name, request, pair.Path("response"));
    }
}

/// <summary>One named request and response pair of an operation, as Microcks holds it.</summary>
internal sealed record MicrocksMessagePair(string Operation, string Name, JsonTree Request, JsonTree Response);
