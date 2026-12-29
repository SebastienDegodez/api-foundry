namespace Foundry.Domain.Access;

/// <summary>
/// The most a personal token of the instance has (A6.2): how long it lasts and what it allows. Each permission holds the ones before it, so that
/// the strongest one allowed tells them all.
/// </summary>
public sealed record TokenBounds(TokenDuration Longest, TokenAbility Strongest)
{
    /// <summary>What Foundry allows by itself: 90 days, and every permission but the administration, which an administrator has to allow.</summary>
    public static readonly TokenBounds Widest = new(TokenDuration.Most, TokenAbility.Proposal);

    /// <summary>The permissions allowed, from the weakest to the strongest.</summary>
    public IReadOnlyList<TokenAbility> Permissions() => [.. Enum.GetValues<TokenAbility>().Where(permission => permission <= Strongest)];

    /// <summary>The duration of a token to create, which has no more than these bounds.</summary>
    /// <exception cref="TokenPermissionNotAllowedException">Its permission is stronger.</exception>
    /// <exception cref="TokenDurationRefusedException">None is given, or it is not between a day and the longest one for this permission.</exception>
    internal TokenDuration Granted(TokenAbility permission, int? days)
    {
        if (permission > Strongest)
        {
            throw new TokenPermissionNotAllowedException();
        }

        var longest = LongestOf(permission);
        return days is >= TokenDuration.Shortest && days <= longest ? TokenDuration.OfDays(days) : throw new TokenDurationRefusedException(longest);
    }

    private int LongestOf(TokenAbility permission) =>
        permission is TokenAbility.Administration ? Math.Min(Longest.Days, TokenDuration.LongestAdministering) : Longest.Days;
}
