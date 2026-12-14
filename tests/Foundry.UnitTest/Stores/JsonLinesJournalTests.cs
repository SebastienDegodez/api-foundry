using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.UnitTest.Stores;

/// <summary>
/// The asynchronous calls of the journal of a team space (§11 Isolation, §11 Scalability): a line is appended after the
/// others, a torn last line gets its end before the next line, and a read gives the lines that are not blank, none when
/// the journal does not exist. Real temporary directories, no double.
/// </summary>
public sealed class JsonLinesJournalTests : IDisposable
{
    private readonly string directory = Directory.CreateTempSubdirectory("foundry-json-lines-").FullName;
    private readonly JsonLinesJournal journal;
    private readonly TeamSpaceId team = new("claims-team");

    public JsonLinesJournalTests() => journal = new JsonLinesJournal(directory, "journal.jsonl");

    public void Dispose() => Directory.Delete(directory, recursive: true);

    [Fact]
    public async Task AppendedLinesAreReadBackInOrder()
    {
        await journal.AppendAsync(team, "{\"n\":1}"u8.ToArray(), TestContext.Current.CancellationToken);
        await journal.AppendAsync(team, "{\"n\":2}"u8.ToArray(), TestContext.Current.CancellationToken);

        string[] lines = await journal.ReadAsync(team, read => read.ToArray(), TestContext.Current.CancellationToken);
        string[] expected = ["{\"n\":1}", "{\"n\":2}"];
        Assert.Equal(expected, lines);
    }

    [Fact]
    public async Task ATornLastLineGetsItsEndBeforeTheNextAppend()
    {
        Directory.CreateDirectory(Path.Combine(directory, "claims-team"));
        await File.WriteAllTextAsync(Path.Combine(directory, "claims-team", "journal.jsonl"), "{\"n\":1}", TestContext.Current.CancellationToken);

        await journal.AppendAsync(team, "{\"n\":2}"u8.ToArray(), TestContext.Current.CancellationToken);

        string[] lines = await journal.ReadAsync(team, read => read.ToArray(), TestContext.Current.CancellationToken);
        string[] expected = ["{\"n\":1}", "{\"n\":2}"];
        Assert.Equal(expected, lines);
    }

    [Fact]
    public async Task AnAppendWaitsForTheGateOfTheFileHeldInProcess()
    {
        var gate = StoreFiles.InProcess(journal.FileOf(team));
        gate.Wait(TestContext.Current.CancellationToken);

        var append = journal.AppendAsync(team, "{\"n\":1}"u8.ToArray(), TestContext.Current.CancellationToken);

        Assert.False(append.IsCompleted);
        Assert.False(File.Exists(journal.FileOf(team)));

        gate.Release();
        await append;
        string[] lines = await journal.ReadAsync(team, read => read.ToArray(), TestContext.Current.CancellationToken);
        string[] expected = ["{\"n\":1}"];
        Assert.Equal(expected, lines);
    }

    [Fact]
    public async Task AJournalThatDoesNotExistReadsNoLine()
    {
        string[] lines = await journal.ReadAsync(team, read => read.ToArray(), TestContext.Current.CancellationToken);

        Assert.Empty(lines);
    }
}
