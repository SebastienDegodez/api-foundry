using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>
/// The lines of the current and of the revised text of one file (E5.3). Beyond <see cref="LargestTable"/> pairs of
/// lines, the longest common sequence is not searched: every current line is removed, then every revised line added,
/// a correct difference whose table would not fit in memory.
/// </summary>
internal sealed record RevisionLines(ValueList<string> Current, ValueList<string> Revised)
{
    internal const long LargestTable = 4_000_000L;

    internal LineDifferences Differences()
    {
        if ((long)Current.Count * Revised.Count > LargestTable)
        {
            return new LineDifferences([.. Each(Current, LineChange.Removed), .. Each(Revised, LineChange.Added)]);
        }

        return new CommonLines(this).Differences();
    }

    private static IEnumerable<LineDifference> Each(IEnumerable<string> lines, LineChange change)
    {
        return lines.Select(text => new LineDifference(change, text));
    }

    internal string LineAt(LineChange change, Position position)
    {
        return change.CurrentStep() == 1 ? Current[position.Current] : Revised[position.Revised];
    }

    internal bool BothHaveLinesAt(Position position)
    {
        return position.Current < Current.Count && position.Revised < Revised.Count;
    }

    /// <summary>Where the two texts are read.</summary>
    internal sealed record Position(int Current, int Revised)
    {
        internal Position After(LineChange change)
        {
            return new Position(Current + change.CurrentStep(), Revised + change.RevisedStep());
        }
    }
}
