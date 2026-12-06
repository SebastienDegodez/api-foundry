namespace Foundry.Application.Proposal;

/// <summary>Read Model: the patched contract, its file name and its text (E3.7).</summary>
public sealed record ContractLinksFile(string Name, string Content);
