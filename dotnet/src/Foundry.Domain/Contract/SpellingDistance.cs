namespace Foundry.Domain.Contract;

/// <summary>The edit distance of two names: the letters to insert, delete or replace to turn one into the other.</summary>
public sealed record SpellingDistance(string From, string To)
{
    public int Letters() => Enumerable.Range(1, From.Length)
        .Aggregate(Enumerable.Range(0, To.Length + 1).ToArray(), NextRow)[To.Length];

    private int[] NextRow(int[] previous, int row)
    {
        var current = new int[previous.Length];
        current[0] = row;
        foreach (var column in Enumerable.Range(1, previous.Length - 1))
        {
            current[column] = Cell(previous, current, row, column);
        }
        return current;
    }

    private int Cell(int[] previous, int[] current, int row, int column)
    {
        var replaced = previous[column - 1] + (From[row - 1] == To[column - 1] ? 0 : 1);
        return Math.Min(replaced, Math.Min(previous[column], current[column - 1]) + 1);
    }
}
