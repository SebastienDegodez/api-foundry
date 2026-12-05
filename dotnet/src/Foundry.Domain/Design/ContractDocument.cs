namespace Foundry.Domain.Design;

/// <summary>A contract as a source gives it: the name of its artifact and its text.</summary>
public sealed record ContractDocument(string Name, string Content);
