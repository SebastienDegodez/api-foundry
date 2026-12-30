namespace Foundry.Domain.Catalogue;

/// <summary>When Microcks sends the messages of an operation: every how many seconds, or in answer to a message it receives.</summary>
public sealed record EventMockPace(int Seconds, bool OnRequest)
{
    /// <summary>Whether this sender keeps the pace, else why not.</summary>
    internal EventMockStanding With(EventMockSender sender)
    {
        if (!sender.Enabled)
        {
            return EventMockStanding.NoComponent;
        }

        if (OnRequest)
        {
            return EventMockStanding.OnRequest;
        }

        if (Seconds <= 0)
        {
            return EventMockStanding.Stopped;
        }

        return sender.Serves(Seconds) ? EventMockStanding.Sent : EventMockStanding.IntervalNotServed;
    }
}
