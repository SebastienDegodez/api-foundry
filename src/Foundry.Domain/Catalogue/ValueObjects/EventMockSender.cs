using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>The component of Microcks that sends the messages of the Events APIs: whether it is switched on, and the intervals it serves in seconds, none when Microcks does not tell them.</summary>
public sealed record EventMockSender(bool Enabled, ValueList<int> Intervals)
{
    /// <summary>Whether it serves this interval: any, when Microcks does not tell them.</summary>
    internal bool Serves(int seconds) => Intervals.Count == 0 || Intervals.Contains(seconds);
}
