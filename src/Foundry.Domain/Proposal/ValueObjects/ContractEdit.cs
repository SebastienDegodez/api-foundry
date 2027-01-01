namespace Foundry.Domain.Proposal;

/// <summary>One change of a contract: a passage of it, as written, and what replaces it.</summary>
public sealed record ContractEdit(string Before, string After);
