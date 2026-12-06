using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>The starts of one lifecycle, in contract order, each state once: the first example answering it wins (E3.5).</summary>
public sealed record LifecycleStarts
{
    public LifecycleStarts(IEnumerable<LifecycleStart> starts)
    {
        Starts = starts.DistinctBy(start => start.State).ToValueList();
    }

    public ValueList<LifecycleStart> Starts { get; }
}
