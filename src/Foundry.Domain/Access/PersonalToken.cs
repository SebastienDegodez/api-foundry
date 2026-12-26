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

    /// <summary>The caller this token makes of its person, as they were last read, within what the instance allows its tokens at this instant.</summary>
    /// <exception cref="PersonalTokenRevokedException">It was revoked, whether its last day is over or not.</exception>
    /// <exception cref="PersonalTokenExpiredException">Its last day is over.</exception>
    /// <exception cref="PersonalTokensClosedException">The administrators closed the personal tokens.</exception>
    /// <exception cref="PersonalTokenAsleepException">Its person has not signed in for too long.</exception>
    public TokenBearer CarriedBy(PersonReading reading, TokenPolicy policy, DateTimeOffset now)
    {
        if (Revocation is not null)
        {
            throw new PersonalTokenRevokedException();
        }

        if (Grant.Terms.Validity.IsOverAt(now))
        {
            throw new PersonalTokenExpiredException();
        }

        policy.RequireOpen();
        return reading.IsTooOldAt(now) ? throw new PersonalTokenAsleepException() : new TokenBearer(reading.Person, policy.Limited(Grant.Terms.Scope));
    }

    /// <summary>This token once revoked: the first revocation stays, whoever revokes it again.</summary>
    public PersonalToken Revoked(TokenRevocation revocation) => new(creation, Revocation ?? revocation);

    /// <summary>Whether it may still serve at this instant: neither revoked nor expired. One that sleeps may: its person wakes it by signing in.</summary>
    public bool ServesAt(DateTimeOffset now) => Revocation is null && !Grant.Terms.Validity.IsOverAt(now);

    /// <summary>Whether it only waits for its person to sign in again (A6.2): it is neither revoked nor expired, and what was last read of them is too old.</summary>
    public bool SleepsAt(DateTimeOffset now, PersonReading reading) => ServesAt(now) && reading.IsTooOldAt(now);

    /// <summary>Whether the lists tell it at this instant: while it serves, then for 90 days.</summary>
    public bool IsToldAt(DateTimeOffset now) => now < (Revocation?.At ?? Grant.Terms.Validity.End) + ToldOnceEnded;
}
