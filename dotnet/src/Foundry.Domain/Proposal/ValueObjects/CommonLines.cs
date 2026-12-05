namespace Foundry.Domain.Proposal;

/// <summary>
/// The longest common sequence of lines of two texts, and the difference it gives: the common lines kept, the others
/// removed then added, in file order (E5.3). <c>lengths[i][j]</c> is the length of the longest common sequence of
/// the current lines from <c>i</c> and the revised lines from <c>j</c>.
/// </summary>
internal sealed class CommonLines
{
    private readonly RevisionLines lines;
    private readonly int[,] lengths;

    internal CommonLines(RevisionLines lines)
    {
        this.lines = lines;
        lengths = new int[lines.Current.Count + 1, lines.Revised.Count + 1];
        for (int current = lines.Current.Count - 1; current >= 0; current--)
        {
            FillRow(current);
        }
    }

    internal LineDifferences Differences()
    {
        List<LineDifference> differences = [];
        RevisionLines.Position position = new(0, 0);
        while (lines.BothHaveLinesAt(position))
        {
            LineChange change = ChangeAt(position);
            differences.Add(new LineDifference(change, lines.LineAt(change, position)));
            position = position.After(change);
        }

        differences.AddRange(Rest(lines.Current, position.Current, LineChange.Removed)
            .Concat(Rest(lines.Revised, position.Revised, LineChange.Added)));
        return new LineDifferences(differences);
    }

    private void FillRow(int current)
    {
        string line = lines.Current[current];
        for (int revised = lines.Revised.Count - 1; revised >= 0; revised--)
        {
            lengths[current, revised] = line == lines.Revised[revised]
                ? lengths[current + 1, revised + 1] + 1
                : Math.Max(lengths[current + 1, revised], lengths[current, revised + 1]);
        }
    }

    private LineChange ChangeAt(RevisionLines.Position position)
    {
        if (lines.Current[position.Current] == lines.Revised[position.Revised])
        {
            return LineChange.Unchanged;
        }

        return lengths[position.Current + 1, position.Revised] >= lengths[position.Current, position.Revised + 1]
            ? LineChange.Removed
            : LineChange.Added;
    }

    private static IEnumerable<LineDifference> Rest(IReadOnlyList<string> texts, int from, LineChange change)
    {
        return texts.Skip(from).Select(text => new LineDifference(change, text));
    }
}
