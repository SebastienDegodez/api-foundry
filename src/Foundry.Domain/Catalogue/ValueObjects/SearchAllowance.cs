namespace Foundry.Domain.Catalogue;

/// <summary>
/// The names the operations of a GraphQL API or the methods of a gRPC service may still be found by, and their characters: a short contract may write few
/// names, each very long, and a short one whose operations all lead to the same long type could ask for millions. The operations share them, one name each in turn.
/// </summary>
internal sealed class SearchAllowance
{
    /// <summary>The names the operations of an API are found by at most.</summary>
    internal const int MostNames = 50_000;

    /// <summary>The characters of these names and of their types at most.</summary>
    internal const int MostCharacters = 1_000_000;

    /// <summary>The names an operation is found by at most.</summary>
    internal const int MostOfAnOperation = 500;

    private int names = MostNames;
    private int characters = MostCharacters;

    /// <summary>Whether no other name fits: none is read any more.</summary>
    internal bool IsSpent() => names == 0 || characters == 0;

    /// <summary>Takes this name and that of its type; refused, and nothing taken, when they no longer fit.</summary>
    internal bool Takes(SearchedLine line)
    {
        if (line.Weight() > characters)
        {
            return false;
        }

        names--;
        characters -= line.Weight();
        return true;
    }

    /// <summary>What each of these operations keeps: its own names first, all of them, then those they open, so that no operation loses its own to what another opens.</summary>
    internal IReadOnlyList<IReadOnlyList<SearchedLine>> Shared(IReadOnlyList<SearchedLines> operations)
    {
        var own = Taken(operations.Select(operation => operation.Own.Take(MostOfAnOperation)));
        var opened = Taken(operations.Zip(own, (operation, kept) => operation.Opened.Take(MostOfAnOperation - kept.Count)));
        return [.. own.Zip(opened, (first, next) => (IReadOnlyList<SearchedLine>)[.. first, .. next])];
    }

    /// <summary>What each of these readings keeps, one line each in turn until none has more or none is left to take.</summary>
    private List<IReadOnlyList<SearchedLine>> Taken(IEnumerable<IEnumerable<SearchedLine>> asked)
    {
        var readings = asked.Select(lines => new SearchReading(lines.GetEnumerator())).ToList();
        var waiting = readings;
        while (waiting.Count > 0)
        {
            waiting = [.. waiting.Where(reading => reading.TakesNext(this))];
        }

        return [.. readings.Select(reading => reading.Taken())];
    }
}
