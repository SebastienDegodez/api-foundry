namespace Foundry.Domain.Catalogue;

/// <summary>
/// The request of an example as Microcks imported it and the pass of the catalogue kept it for a reviewed example (FR-104,
/// FR-105, EP-001-S08): where it is sent, its target, and what it carries, its message. Read only: the trial on the mock
/// sends it as it is.
/// </summary>
public sealed record ExampleRequest(ExampleTarget Target, ExampleMessage Message);

/// <summary>Where the request of an example is sent: its verb (<c>POST</c>) and its route under the mock of its API.</summary>
public sealed record ExampleTarget(string Method, ExampleRoute Route);

/// <summary>
/// The route of the request of an example: its path resolved with the path parameters of the example (<c>/refunds</c>) and
/// its query string, empty when none.
/// </summary>
public sealed record ExampleRoute(string Path, string Query);

/// <summary>What the request of an example carries: the headers it declares and its body as text, empty when none.</summary>
public sealed record ExampleMessage(IReadOnlyDictionary<string, string> Headers, string Body);
