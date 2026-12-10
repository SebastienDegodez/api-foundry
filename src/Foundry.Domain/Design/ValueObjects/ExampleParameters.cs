namespace Foundry.Domain.Design;

/// <summary>
/// The parameters of an example request by name, in contract order, and the headers it sends: <c>Accept</c> when its
/// response may be served in several media types, so that Microcks serves the one the example answers.
/// </summary>
public sealed class ExampleParameters
{
    private const string Accept = "Accept";

    private readonly OrderedDictionary<string, ExampleValue> parameters;
    private readonly OrderedDictionary<string, string> headers;

    public ExampleParameters(IReadOnlyDictionary<string, ExampleValue> parameters)
        : this(parameters, new Dictionary<string, string>())
    {
    }

    private ExampleParameters(IReadOnlyDictionary<string, ExampleValue> parameters, IReadOnlyDictionary<string, string> headers)
    {
        this.parameters = OrderedMaps.Copy(parameters);
        this.headers = OrderedMaps.Copy(headers);
    }

    public bool IsEmpty() => parameters.Count == 0;

    public void ForEach(Action<string, ExampleValue> parameter)
    {
        foreach (var entry in parameters)
        {
            parameter(entry.Key, entry.Value);
        }
    }

    /// <summary>Whether the request sends a header.</summary>
    public bool SendsHeaders() => headers.Count > 0;

    public void ForEachHeader(Action<string, string> header)
    {
        foreach (var entry in headers)
        {
            header(entry.Key, entry.Value);
        }
    }

    /// <summary>The same parameters, the request asking for that media type by <c>Accept</c>.</summary>
    internal ExampleParameters Accepting(MediaType mediaType) =>
        new(parameters, new Dictionary<string, string>(headers) { [Accept] = mediaType.Value });
}
