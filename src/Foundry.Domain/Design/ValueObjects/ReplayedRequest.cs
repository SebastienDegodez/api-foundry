namespace Foundry.Domain.Design;

/// <summary>
/// The request an example carries, as the mock receives it (#626): its parameters, its headers and its body, plus the
/// credential its operation requires unless the example is the one answering its absence. Reads each value of a dispatch
/// rule as text: the text of a JSON string, else the JSON of the value; none when the request does not send it.
/// </summary>
public sealed class ReplayedRequest(Example example, RequiredCredential? credential) : IDispatchValueVisitor<string?>
{
    private const string Credential = "credential";

    public string? Body(BodyValue value) => example.Request().Body is { } body ? Text(JsonPointer.At(body, value.Location)) : null;

    public string? Path(PathValue value) => Text(example.Request().Parameters.Value(value.Name));

    public string? Query(QueryValue value) => Text(example.Request().Parameters.Value(value.Name));

    public string? Header(HeaderValue value) =>
        string.Equals(credential?.Header, value.Name, StringComparison.OrdinalIgnoreCase)
            ? Credential
            : example.Request().Parameters.Header(value.Name);

    /// <summary>The text a value is compared as: the text of a JSON string, else its JSON.</summary>
    internal static string? Text(ExampleValue? value) => value is null ? null : TextOf(value);

    private static string TextOf(ExampleValue value) => value.IsText() ? JsonStrings.Unquoted(value.Json) : value.Json;
}
