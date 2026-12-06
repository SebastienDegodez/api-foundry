namespace Foundry.Domain.Design;

/// <summary>The calls of a divergence, its evidence and the values it names (E2.9).</summary>
internal sealed class DivergenceCount
{
    private readonly DivergenceEvidence evidence = new();
    private readonly ValueTally values = new();

    internal void Add(FindingDetail detail, string? trace)
    {
        evidence.Add(trace);
        if (detail.Value is { } value)
        {
            values.Add(value);
        }
    }

    internal DivergenceEvidence Evidence() => evidence;

    internal ValueTally Values() => values;
}
