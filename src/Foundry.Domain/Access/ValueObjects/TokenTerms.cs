namespace Foundry.Domain.Access;

/// <summary>What a personal token is limited to, and until when.</summary>
public sealed record TokenTerms(TokenScope Scope, TokenValidity Validity);
