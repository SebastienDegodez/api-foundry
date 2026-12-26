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

    /// <summary>The duration of a token to create, which has no more than these bounds.</summary>
    /// <exception cref="TokenPermissionNotAllowedException">Its permission is stronger.</exception>
    /// <exception cref="TokenDurationRefusedException">None is given, or it is not between a day and the longest one.</exception>
    internal TokenDuration Granted(TokenAbility permission, int? days)
    {
        if (permission > Strongest)
        {
            throw new TokenPermissionNotAllowedException();
        }

        return days is >= TokenDuration.Shortest && days <= Longest.Days ? TokenDuration.OfDays(days) : throw new TokenDurationRefusedException(Longest.Days);
    }
}
