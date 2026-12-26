namespace Foundry.Domain.Access;

/// <summary>What a person created: whose token it is, and its limits.</summary>
public sealed record TokenGrant(TokenLabel Label, TokenTerms Terms);
