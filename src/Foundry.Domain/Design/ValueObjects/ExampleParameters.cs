namespace Foundry.Domain.Design;

/// <summary>
/// The parameters of an example request by name, in contract order, and the headers it sends: those the contract declares
/// (#965), and <c>Accept</c> when its response may be served in several media types, so that Microcks serves the one the
/// example answers.
/// </summary>
/// <remarks>
/// Despite its name, it carries the request's headers as well as its parameters: the APIExamples writer writes both under
/// <c>request</c> (<c>parameters</c>, then <c>headers</c>). The headers are kept apart from the parameters, so a header
/// never reads as a parameter of the contract.
/// </remarks>
public sealed class ExampleParameters
{
    private const string Accept = "Accept";

    private readonly OrderedDictionary<string, ExampleValue> parameters;
    private readonly OrderedDictionary<string, string> headers;

    public ExampleParameters(IReadOnlyDictionary<string, ExampleValue> parameters)
        : this(parameters, new Dictionary<string, string>())
    {
    }

    /// <summary>The parameters and the headers of a request already written.</summary>
    public ExampleParameters(IReadOnlyDictionary<string, ExampleValue> parameters, IReadOnlyDictionary<string, string> headers)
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

    /// <summary>
    /// The path template with each parameter it names replaced by its value, escaped as a path segment:
    /// <c>/customers/{siren}</c> is <c>/customers/552100554</c>.
    /// </summary>
    internal string Filled(string template) =>
        parameters.Aggregate(template, (path, parameter) =>
            path.Replace("{" + parameter.Key + "}", Uri.EscapeDataString(parameter.Value.Text()), StringComparison.Ordinal));

    /// <summary>Each parameter and each header but <c>Accept</c>, as text.</summary>
    internal IEnumerable<string> Sent() =>
        parameters.Select(parameter => parameter.Key + "=" + parameter.Value.Text())
            .Concat(headers.Where(header => header.Key != Accept).Select(header => header.Key + ": " + header.Value));

    /// <summary>The names of its parameters, in contract order.</summary>
    internal IEnumerable<string> Names() => parameters.Keys;

    /// <summary>The value of the parameter of that name; none when the request does not send it.</summary>
    internal ExampleValue? Value(string name) => parameters.GetValueOrDefault(name);

    /// <summary>The names of the headers it sends.</summary>
    internal IEnumerable<string> HeaderNames() => headers.Keys;

    /// <summary>The values of the headers it sends.</summary>
    internal IEnumerable<string> HeaderValues() => headers.Values;

    /// <summary>The characters it is written with, names and values.</summary>
    internal long Characters() =>
        parameters.Sum(parameter => (long)parameter.Key.Length + parameter.Value.Json.Length) + headers.Sum(header => (long)header.Key.Length + header.Value.Length);

    /// <summary>The value of the header of that name, in any case; none when the request does not send it.</summary>
    internal string? Header(string name) =>
        headers.Where(header => string.Equals(header.Key, name, StringComparison.OrdinalIgnoreCase)).Select(header => header.Value).FirstOrDefault();

    /// <summary>The same parameters and headers, without the parameter of that name (#626).</summary>
    internal ExampleParameters Without(string name) =>
        new(new OrderedDictionary<string, ExampleValue>(parameters.Where(parameter => parameter.Key != name)), headers);

    /// <summary>The same parameters and headers, without the header of that name, in any case (#965).</summary>
    internal ExampleParameters WithoutHeader(string name) =>
        new(parameters, new OrderedDictionary<string, string>(headers.Where(header => !string.Equals(header.Key, name, StringComparison.OrdinalIgnoreCase))));

    /// <summary>The same parameters, the request asking for that media type by <c>Accept</c>.</summary>
    internal ExampleParameters Accepting(MediaType mediaType) =>
        new(parameters, new OrderedDictionary<string, string>(headers) { [Accept] = mediaType.Value });
}
