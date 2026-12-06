namespace Foundry.Domain.Design;

/// <summary>A link and where it comes from (E3.4).</summary>
public sealed record TracedLink(ContractLink Link, LinkSource Origin);
