namespace Foundry.UnitTest.Proposal;

using Foundry.Domain.Proposal;

/// <summary>Port of FileRevisionTest.java.</summary>
public sealed class FileRevisionTests
{
    [Fact]
    public void KeepsTheLongestCommonSequenceOfLines()
    {
        LineDifferences differences = new FileRevision("a\nb\nc\nd\n", "b\nx\nd\ny\n").Differences();
        Assert.Equal([Removed("a"), Kept("b"), Removed("c"), Added("x"), Kept("d"), Added("y")], differences.Stream().ToList());
    }

    // From its very first line, the common sequence decides whether a line is added or removed
    [Fact]
    public void ALineAddedBeforeTheCommonLinesKeepsThem()
    {
        LineDifferences differences = new FileRevision("a\nb\nc\n", "x\na\nb\ny\n").Differences();
        Assert.Equal([Added("x"), Kept("a"), Kept("b"), Removed("c"), Added("y")], differences.Stream().ToList());
    }

    [Fact]
    public void AChangeTooLargeForTheCommonSequenceKeepsNoLineInItsMiddle()
    {
        LineDifferences differences = new FileRevision(
            "head\n" + Numbered("old", 1000) + "same\n" + Numbered("old", 1000) + "tail\n",
            "head\n" + Numbered("new", 1000) + "same\n" + Numbered("new", 999) + "tail\n").Differences();
        Assert.Equal([Kept("head"), Kept("tail")],
            differences.Stream().Where(line => line.Change == LineChange.Unchanged).ToList());
    }

    // Lines added around the only common line keep it: the table holds the longest common sequence after each pair
    [Fact]
    public void LinesAddedAroundTheOnlyCommonLineKeepIt() =>
        Assert.Equal([Added("x"), Added("y"), Kept("a"), Added("z")],
            new FileRevision("a\n", "x\ny\na\nz\n").Differences().Stream().ToList());

    [Fact]
    public void RemovedLinesAtTheEndAreRemoved()
    {
        LineDifferences differences = new FileRevision("a\nb\nc\n", "a\n").Differences();
        Assert.Equal([Kept("a"), Removed("b"), Removed("c")], differences.Stream().ToList());
        Assert.Equal(2, differences.Removed());
    }

    [Fact]
    public void TheCommonEndNeverTakesALineTheCommonStartKept() =>
        Assert.Equal([Kept("a"), Kept("a"), Added("a")],
            new FileRevision("a\na\n", "a\na\na\n").Differences().Stream().ToList());

    [Fact]
    public void ARevisionOfOnlyTheLineEndingsChangesNothing()
    {
        Assert.True(new FileRevision("name\r\nEclair\r\n", "name\nEclair\n").ChangesNothing());
        Assert.Equal([Kept("name"), Kept("Eclair")],
            new FileRevision("name\r\nEclair\r\n", "name\nEclair\n").Differences().Stream().ToList());
    }

    [Fact]
    public void ARevisionOfOnlyTheFinalLineEndingChangesNothing() =>
        Assert.True(new FileRevision("name\nEclair\n", "name\nEclair").ChangesNothing());

    [Fact]
    public void AChangeTooLargeForTheCommonSequenceRemovesThenAddsItsLines()
    {
        string current = Numbered("old", 2001);
        string revised = Numbered("new", 2000);
        LineDifferences differences = new FileRevision("head\n" + current + "tail\n", "head\n" + revised + "tail\n")
            .Differences();
        Assert.Equal(2001, differences.Removed());
        Assert.Equal(2000, differences.Added());
        Assert.Equal(Kept("head"), differences.Stream().First());
        Assert.Equal(Removed("old 0"), differences.Stream().Skip(1).First());
        Assert.Equal(Added("new 0"), differences.Stream().Skip(2002).First());
        Assert.Equal(Kept("tail"), differences.Stream().Last());
    }

    [Fact]
    public void AChangeOfExactlyTheLargestTableStillKeepsItsCommonLines()
    {
        LineDifferences differences = new FileRevision(Numbered("line", 1999) + "same\n",
            "same\n" + Numbered("other", 1999)).Differences();
        Assert.Equal([Kept("same")], differences.Stream().Where(line => line.Change == LineChange.Unchanged).ToList());
    }

    private static string Numbered(string word, int count) =>
        string.Concat(Enumerable.Range(0, count).Select(index => word + " " + index + "\n"));

    private static LineDifference Kept(string text) => new(LineChange.Unchanged, text);

    private static LineDifference Added(string text) => new(LineChange.Added, text);

    private static LineDifference Removed(string text) => new(LineChange.Removed, text);
}
