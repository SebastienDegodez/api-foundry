namespace Foundry.Application.Design.Published;

/// <summary>
/// The request of an example Microcks imported, as Test design publishes it (EP-001-S08): its operation by its key
/// (<c>POST /refunds</c>), the name of the example, its verb, its path resolved with the path parameters of the example, its
/// query string (empty when none), the headers it declares and its body as text (empty when none).
/// </summary>
public sealed record PublishedExampleRequest(
    string Operation,
    string Example,
    string Method,
    string Path,
    string Query,
    IReadOnlyDictionary<string, string> Headers,
    string Body);
