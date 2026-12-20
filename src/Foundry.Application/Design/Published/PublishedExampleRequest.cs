namespace Foundry.Application.Design.Published;

/// <summary>
/// Published language (EP-001-S08): the request of an example Microcks imported, as the example writes it: its operation by
/// its key (<c>POST /refunds</c>), its name, its verb, its path with the parameters of the example in place, its query
/// string (empty when none), the headers it declares and its body as text (empty when none).
/// </summary>
public sealed record PublishedExampleRequest(
    string Operation,
    string Example,
    string Method,
    string Path,
    string Query,
    IReadOnlyDictionary<string, string> Headers,
    string Body)
{
    /// <summary>The status of the response of the example as Microcks writes it (<c>201</c>); empty when none (EP-001-S22).</summary>
    public string ResponseStatus { get; init; } = string.Empty;

    /// <summary>The body of the response of the example as text; empty when none (EP-001-S22).</summary>
    public string ResponseBody { get; init; } = string.Empty;
}
