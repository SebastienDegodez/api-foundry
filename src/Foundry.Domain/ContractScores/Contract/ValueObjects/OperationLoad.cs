namespace Foundry.Domain.ContractScores.Contract;

/// <summary>What a caller writes in a body: its fields, those of one item of each list, and how many objects are nested in it; those only the API writes are not counted.</summary>
public sealed record SentBody(int Fields, int Levels)
{
    /// <summary>The fields, and the levels, a structured output of a model takes at most.</summary>
    private const int MostFields = 100;
    private const int MostLevels = 5;

    /// <summary>Whether it is more than an agent can be asked to write.</summary>
    internal bool IsTooHeavy() => Fields > MostFields || Levels > MostLevels;
}

/// <summary>The rows an answer lists: how many tokens one weighs, and how they are held.</summary>
public sealed record ListedRows(int Tokens, RowsHolder Holder);

/// <summary>What holds the rows of an answer: an object around them, or the answer itself; and how many it holds at most, none when it does not tell.</summary>
public sealed record RowsHolder(bool IsAnObject, int? Maximum);

/// <summary>A list an agent reads: how many tokens a row of it weighs, and how many rows a page holds at most, none when the contract writes no maximum.</summary>
public sealed record ReadList(int RowTokens, int? Maximum)
{
    /// <summary>The tokens of an answer beyond which the study of the grid measured that agents answer worse.</summary>
    public const int PageTokens = 10_000;

    /// <summary>The usual sizes of a page, the largest first.</summary>
    private static readonly int[] UsualSizes = [100, 50, 20, 10, 5, 2, 1];

    /// <summary>The first number of rows that weighs too much.</summary>
    public int TooManyRows() => (PageTokens / RowTokens) + 1;

    /// <summary>The largest usual size of a page that does not weigh too much; none when a single row does.</summary>
    public int? SuggestedMaximum() => UsualSizes.Where(size => size < TooManyRows()).Select(size => (int?)size).FirstOrDefault();

    /// <summary>Whether nothing tells how many rows a page holds.</summary>
    internal bool HasNoMaximum() => Maximum is null;

    /// <summary>Whether a full page weighs too much.</summary>
    internal bool HasTooLongPages() => Maximum >= TooManyRows();

    /// <summary>What a full page weighs; a row, when no page tells its size.</summary>
    internal long Tokens() => (long)RowTokens * (Maximum ?? 1);
}
