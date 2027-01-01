namespace Foundry.Domain.Catalogue;

/// <summary>Some lines of a contract that follow one another, as written.</summary>
public sealed record ContractPart(PartLines Lines, string Text);
