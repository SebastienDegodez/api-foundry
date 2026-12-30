namespace Foundry.Domain.Catalogue;

/// <summary>The names of an operation a search reads one at a time, and those it took: the next one is made only when it is its turn.</summary>
internal sealed class SearchReading(IEnumerator<SearchedLine> lines)
{
    private readonly List<SearchedLine> taken = [];

    /// <summary>Takes the next name; false once there is none, or none the allowance accepts.</summary>
    internal bool TakesNext(SearchAllowance allowance)
    {
        if (!lines.MoveNext() || !allowance.Takes(lines.Current))
        {
            return false;
        }

        taken.Add(lines.Current);
        return true;
    }

    internal IReadOnlyList<SearchedLine> Taken() => taken;
}
