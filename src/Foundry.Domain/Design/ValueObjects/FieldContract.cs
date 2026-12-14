namespace Foundry.Domain.Design;

/// <summary>A contract the field comparison reads: where it was read, and its owner and REST contract.</summary>
public sealed record FieldContract(ReadOrigin Origin, OwnedContract Owned);
