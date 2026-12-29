namespace Foundry.Domain.Access;

/// <summary>How many days a personal token lasts (A6.1): never without an end, 90 days at most.</summary>
public sealed record TokenDuration
{
    public const int Shortest = 1;

    public const int Longest = 90;

    /// <summary>The days at most of a token that administers.</summary>
    public const int LongestAdministering = 30;

    /// <summary>What a token lasts at most, whatever the administrators decide.</summary>
    public static readonly TokenDuration Most = new(Longest);

    private TokenDuration(int days)
    {
        Days = days;
    }

    public int Days { get; }

    /// <summary>The duration of this number of days.</summary>
    /// <exception cref="TokenDurationRefusedException">None is given, or it is not between a day and 90 days.</exception>
    public static TokenDuration OfDays(int? days) => days is >= Shortest and <= Longest ? new TokenDuration(days.Value) : throw new TokenDurationRefusedException(Longest);
}
