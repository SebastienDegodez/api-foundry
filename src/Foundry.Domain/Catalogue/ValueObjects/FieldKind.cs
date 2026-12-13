using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>What a field of a proposed contract is: required or not, and the types the traffic showed it with; never a value.</summary>
public sealed record FieldKind(bool Required, ValueList<string> Types);
