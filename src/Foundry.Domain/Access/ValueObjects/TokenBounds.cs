namespace Foundry.Domain.Access;

/// <summary>
/// The most a personal token of the instance has (A6.2): how long it lasts and what it allows. Each permission holds the ones before it, so that
/// the strongest one allowed tells them all.
/// </summary>
public sealed record TokenBounds(TokenDuration Longest, TokenAbility Strongest)
{
    /// <summary>What Foundry allows by itself: 90 days, and the three permissions.</summary>
    public static readonly TokenBounds Widest = new(TokenDuration.Most, TokenAbility.Proposal);

    /// <summary>The permissions allowed, from the weakest to the strongest.</summary>
    public IReadOnlyList<TokenAbility> Permissions() => [.. Enum.GetValues<TokenAbility>().Where(permission => permission <= Strongest)];

    /// <summary>Refuses a token to create that would have more.</summary>
    /// <exception cref="TokenPermissionNotAllowedException">Its permission is stronger.</exception>
    /// <exception cref="TokenDurationRefusedException">It would last longer.</exception>
    internal void Require(TokenAbility permission, TokenDuration duration)
    {
        if (permission > Strongest)
        {
            throw new TokenPermissionNotAllowedException();
        }

        if (duration.Days > Longest.Days)
        {
            throw new TokenDurationRefusedException(Longest.Days);
        }
    }
}
