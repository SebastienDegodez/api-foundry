namespace Foundry.Application.Shared.ContractAudits;

/// <summary>The contract of an API imported into Microcks, as Contract governance reads it: its artifact name and its text, raw.</summary>
public sealed record ContractText(string Artifact, string Content);
