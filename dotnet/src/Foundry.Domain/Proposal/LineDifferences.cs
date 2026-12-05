namespace Foundry.Domain.Proposal;

/// <summary>The lines of the difference between two texts, in file order (E5.3).</summary>
public sealed class LineDifferences
{
    private readonly IReadOnlyList<LineDifference> lines;

    public LineDifferences(IReadOnlyList<LineDifference> lines)
    {
        this.lines = [.. lines];
    }

    public IEnumerable<LineDifference> Stream()
    {
        return lines;
    }

    public int Added()
    {
        return Count(LineChange.Added);
    }

    public int Removed()
    {
        return Count(LineChange.Removed);
    }

    private int Count(LineChange change)
    {
        return lines.Count(line => line.Change == change);
    }
}
