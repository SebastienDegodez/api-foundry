namespace Foundry.Domain.Access;

/// <summary>The calls of a personal token that hold a place in a minute of the clock (NFR-A04).</summary>
public sealed record TokenCalls(ClockMinute Minute, int Made)
{
    /// <summary>The calls a minute takes: far more than a pipeline makes, far less than it takes to weigh on the instance.</summary>
    public const int MostInAMinute = 600;

    /// <summary>These calls and one more, made at this instant.</summary>
    /// <exception cref="TooManyTokenCallsException">The minute is full: the token waits for the next one.</exception>
    public TokenCalls WithOneMoreAt(DateTimeOffset now) =>
        Made < MostInAMinute ? this with { Made = Made + 1 } : throw new TooManyTokenCallsException(Minute.SecondsLeftAt(now));
}
