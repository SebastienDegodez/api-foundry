using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>What the request of an example carries (FR-104, EP-001-S08): the headers it declares, in their order, and its body as text, none when it has none.</summary>
public sealed record ExampleMessage(ValueList<RequestHeader> Headers, string? Body);
