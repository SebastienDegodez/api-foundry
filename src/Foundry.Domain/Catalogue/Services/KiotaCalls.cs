using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The template of a call in C# of a migration guide (FR-304, FR-410, Q2): the call the .NET client Kiota generates names for
/// an operation, filled with the values of the request of a verified example. Each segment of the path of the operation is a
/// property (<c>.Payments</c>), a segment that is only a path parameter an indexer holding the example's value as the
/// contract types it (<c>["pay-7731"]</c>, <c>[42]</c>, <c>[Guid.Parse("…")]</c>), then the HTTP method followed by <c>Async</c>; the body a target-typed object initializer, the
/// query parameters set in the request configuration. Not compiled, and independent of the generator of EP-004.
/// </summary>
internal static class KiotaCalls
{
    private const string Unknown = "…";

    /// <summary>The call of this operation (<c>POST /payments/{paymentId}/refunds</c>) with this request.</summary>
    internal static string Written(OperationKey operation, CallRequest request)
    {
        var verb = operation.Value.Split(' ', 2)[0];
        var template = operation.Value[(verb.Length + 1)..];
        string[] arguments = [.. Body(request.Body), .. Configuration(request.Address.Query)];
        return "await client" + Chain(template, request.Address.Path) + "." + KiotaNames.Method(verb) + "(" + string.Join(", ", arguments) + ");";
    }

    /// <summary>The properties and indexers of the path: <c>.Payments["pay-7731"].Refunds</c>.</summary>
    private static string Chain(string template, CallPath path)
    {
        var segments = Segments(template);
        var values = Segments(path.Text);
        return string.Concat(segments.Select((segment, rank) => Step(path, segment, values.Count == segments.Count ? values[rank] : Unknown)));
    }

    private static string Step(CallPath path, string segment, string value) =>
        segment.StartsWith('{') && segment.EndsWith('}')
            ? "[" + path.Index(segment[1..^1], Uri.UnescapeDataString(value)) + "]"
            : "." + KiotaNames.Property(segment);

    private static List<string> Segments(string path) => [.. path.Split('/', StringSplitOptions.RemoveEmptyEntries)];

    private static IEnumerable<string> Body(CallValue? body) => body is null ? [] : [body.Written(0)];

    /// <summary>The query parameters, set in the request configuration Kiota offers; none when the example sets none.</summary>
    private static IEnumerable<string> Configuration(ValueList<CallMember> query) =>
        query.Count == 0
            ? []
            : ["config =>\n{\n" + string.Concat(query.Select(parameter => "    config.QueryParameters." + parameter.Written(1) + ";\n")) + "}"];
}
