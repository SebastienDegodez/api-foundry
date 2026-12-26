namespace Foundry.Domain.Access;

/// <summary>
/// A token a person created to run the command line in their name (A6.1), limited to one team space and to a permission, until a day it
/// always has or until someone revokes it (A6.4). It never holds the token itself, only its fingerprint.
/// </summary>
public sealed class PersonalToken
{
    /// <summary>How long the lists still tell a token that serves no more: time enough to understand what stopped, not for ever.</summary>
    private static readonly TimeSpan ToldOnceEnded = TimeSpan.FromDays(90);

    private readonly TokenCreation creation;

    public PersonalToken(TokenKey key, TokenGrant grant)
        : this(new TokenCreation(key, grant), null)
    {
    }

    private PersonalToken(TokenCreation creation, TokenRevocation? revocation)
    {
        this.creation = creation;
        Revocation = revocation;
    }

    public TokenKey Key => creation.Key;

    public TokenGrant Grant => creation.Grant;

    /// <summary>Who revoked it and when; none while nobody did.</summary>
    public TokenRevocation? Revocation { get; }

    /// <summary>The caller this token makes of its person, at this instant.</summary>
    /// <exception cref="PersonalTokenRevokedException">It was revoked, whether its last day is over or not.</exception>
    /// <exception cref="PersonalTokenExpiredException">Its last day is over.</exception>
    public TokenBearer CarriedBy(IdentifiedPerson person, DateTimeOffset now)
    {
        if (Revocation is not null)
        {
            throw new PersonalTokenRevokedException();
        }

        return Grant.Terms.Validity.IsOverAt(now) ? throw new PersonalTokenExpiredException() : new TokenBearer(person, Grant.Terms.Scope);
    }

    /// <summary>This token once revoked: the first revocation stays, whoever revokes it again.</summary>
    public PersonalToken Revoked(TokenRevocation revocation) => new(creation, Revocation ?? revocation);

    /// <summary>Whether it still serves at this instant: neither revoked nor expired.</summary>
    public bool ServesAt(DateTimeOffset now) => Revocation is null && !Grant.Terms.Validity.IsOverAt(now);

    /// <summary>Whether the lists tell it at this instant: while it serves, then for 90 days.</summary>
    public bool IsToldAt(DateTimeOffset now) => now < (Revocation?.At ?? Grant.Terms.Validity.End) + ToldOnceEnded;
}
