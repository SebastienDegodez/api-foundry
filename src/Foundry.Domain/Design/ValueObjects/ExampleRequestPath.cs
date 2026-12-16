namespace Foundry.Domain.Design;

/// <summary>
/// The path and the query string of the request of an example Microcks imported (FR-104, FR-105, EP-001-S08): Microcks
/// keeps the parameters of the request of an example in one list, those of its path among those of its query. The path
/// template of its operation (<c>/payments/{paymentId}/capture</c>) takes each parameter it names in place, escaped as a
/// segment; the others make the query string, in their order, each escaped.
/// </summary>
public sealed record ExampleRequestPath
{
    private ExampleRequestPath(string path, string query)
    {
        Path = path;
        Query = query;
    }

    /// <summary>The path, its parameters in place (<c>/payments/pay_31Fz9c/capture</c>).</summary>
    public string Path { get; }

    /// <summary>The query string, without its <c>?</c>; empty when none.</summary>
    public string Query { get; }

    /// <summary>The path and the query string of the request whose path template is <paramref name="template"/>, with these parameters.</summary>
    public static ExampleRequestPath Of(string template, IEnumerable<KeyValuePair<string, string>> parameters)
    {
        ArgumentNullException.ThrowIfNull(template);
        var given = parameters.ToList();
        var inPath = given.Where(parameter => template.Contains(Placeholder(parameter.Key), StringComparison.Ordinal)).ToList();
        var path = inPath.Aggregate(template, (resolved, parameter) =>
            resolved.Replace(Placeholder(parameter.Key), Uri.EscapeDataString(parameter.Value), StringComparison.Ordinal));
        var query = string.Join('&', given.Where(parameter => !inPath.Contains(parameter))
            .Select(parameter => Uri.EscapeDataString(parameter.Key) + "=" + Uri.EscapeDataString(parameter.Value)));
        return new(path, query);
    }

    private static string Placeholder(string name) => "{" + name + "}";
}
