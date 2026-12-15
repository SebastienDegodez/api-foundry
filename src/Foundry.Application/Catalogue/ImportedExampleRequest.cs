namespace Foundry.Application.Catalogue;

/// <summary>
/// The request of an example Microcks imported (EP-001-S08): its operation by its key (<c>POST /refunds</c>), its name, and
/// the request as the example writes it: its verb, its path with the parameters of the example in place, its query string
/// (empty when none), the headers it declares and its body as text (empty when none).
/// </summary>
public sealed record ImportedExampleRequest(
    string Operation,
    string Example,
    string Method,
    string Path,
    string Query,
    IReadOnlyDictionary<string, string> Headers,
    string Body);
