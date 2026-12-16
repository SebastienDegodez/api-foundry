namespace Foundry.Application.Design.Published;

/// <summary>
/// Published language (FR-104, EP-001-S08): the request of an example as Microcks imported it, raw: its operation
/// (<c>POST /payments/{paymentId}/capture</c>), its name, its parameters (those of the path and of the query string, in
/// their order), the headers it declares, each with its values joined, and its body as text, none when it has none.
/// </summary>
public sealed record PublishedExampleRequest(
    string Operation, string Example, IReadOnlyList<PublishedRequestPart> Parameters, IReadOnlyList<PublishedRequestPart> Headers, string? Body);

/// <summary>A parameter or a header of the request of an example: its name and its value.</summary>
public sealed record PublishedRequestPart(string Name, string Value);
