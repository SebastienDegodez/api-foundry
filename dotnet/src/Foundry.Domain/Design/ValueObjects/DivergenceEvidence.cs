namespace Foundry.Domain.Design;

/// <summary>
/// The calls a divergence concerns and its evidence (E2.9): the trace ids of the first <see cref="MostTraces"/>
/// calls that have one, in the order received; a call without trace (a HAR call) is counted, never listed.
/// </summary>
internal sealed class DivergenceEvidence
{
    internal const int MostTraces = 3;

    private readonly List<string> traces = [];
    private int calls;

    internal void Add(string? trace)
    {
        calls++;
        if (trace is not null && traces.Count < MostTraces)
        {
            traces.Add(trace);
        }
    }

    internal int Calls => calls;

    internal IReadOnlyList<string> Traces()
    {
        return [.. traces];
    }

    /// <summary>The calls concerned not listed as a trace.</summary>
    internal int Unlisted()
    {
        return calls - traces.Count;
    }
}
