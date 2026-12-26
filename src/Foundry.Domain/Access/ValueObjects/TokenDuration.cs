namespace Foundry.Domain.Access;

/// <summary>How many days a personal token lasts (A6.1): never without an end, a year at most.</summary>
public sealed record TokenDuration
{
    public const int Shortest = 1;

    public const int Longest = 365;

    private TokenDuration(int days)
    {
        Days = days;
    }

    public int Days { get; }

    /// <summary>The duration of this number of days.</summary>
    /// <exception cref="TokenDurationRefusedException">None is given, or it is not between a day and a year.</exception>
    public static TokenDuration OfDays(int? days) => days is >= Shortest and <= Longest ? new TokenDuration(days.Value) : throw new TokenDurationRefusedException();
}
