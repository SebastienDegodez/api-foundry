namespace Foundry.Domain.Access;

/// <summary>A personal token as its person created it, which nothing changes afterwards.</summary>
public sealed record TokenCreation(TokenKey Key, TokenGrant Grant);
