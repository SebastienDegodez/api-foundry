namespace Foundry.Domain.Access;

/// <summary>
/// A token a person created to run the command line in their name (A6.1), limited to one team space and to a permission, until a day it
/// always has. It never holds the token itself, only its fingerprint.
/// </summary>
public sealed class PersonalToken(TokenKey key, TokenGrant grant)
{
    public TokenKey Key { get; } = key;

    public TokenGrant Grant { get; } = grant;

    /// <summary>The caller this token makes of its person, at this instant.</summary>
    /// <exception cref="PersonalTokenExpiredException">Its last day is over.</exception>
    public TokenBearer CarriedBy(IdentifiedPerson person, DateTimeOffset now) =>
        Grant.Terms.Validity.IsOverAt(now) ? throw new PersonalTokenExpiredException() : new TokenBearer(person, Grant.Terms.Scope);
}
