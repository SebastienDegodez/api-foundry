namespace Foundry.Domain.Catalogue;

/// <summary>
/// The request of an example Microcks imported (FR-104, EP-001-S08): what it targets under the mock of its API, and what it
/// carries. It pre-fills the trial of the operation on its mock, read only, and is sent as it is.
/// </summary>
public sealed record ExampleRequest(ExampleTarget Target, ExampleMessage Message);
