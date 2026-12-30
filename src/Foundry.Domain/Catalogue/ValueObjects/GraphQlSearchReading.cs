namespace Foundry.Domain.Catalogue;

/// <summary>The lines of an operation a search reads one at a time, and those it took: the next one is made only when it is its turn.</summary>
internal sealed class GraphQlSearchReading(IEnumerator<GraphQlRow> lines)
{
    private readonly List<GraphQlRow> taken = [];

    /// <summary>Takes the next line; false once there is none, or none the allowance accepts.</summary>
    internal bool TakesNext(GraphQlSearchAllowance allowance)
    {
        if (!lines.MoveNext() || !allowance.Takes(lines.Current))
        {
            return false;
        }

        taken.Add(lines.Current);
        return true;
    }

    internal IReadOnlyList<GraphQlRow> Taken() => taken;
}
