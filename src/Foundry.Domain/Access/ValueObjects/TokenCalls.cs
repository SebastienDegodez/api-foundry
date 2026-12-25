namespace Foundry.Domain.Access;

/// <summary>The calls of a personal token already accepted in the current minute of the clock (NFR-A04).</summary>
public sealed record TokenCalls(int Accepted)
{
    /// <summary>The calls accepted in a minute: far more than a pipeline makes, far less than it takes to weigh on the instance.</summary>
    public const int MostInAMinute = 600;

    /// <summary>Refuses one more call at this instant once the minute is full.</summary>
    /// <exception cref="TooManyTokenCallsException">The token waits for the next minute.</exception>
    public void RequireRoomAt(DateTimeOffset now)
    {
        if (Accepted >= MostInAMinute)
        {
            throw new TooManyTokenCallsException(ClockMinute.At(now).SecondsLeftAt(now));
        }
    }
}
