using Foundry.UnitTest.ProposalAdapters;

namespace Foundry.UnitTest.StateStorage;

/// <summary>The suite on the files of <c>foundry.decisions.directory</c>, the default mode.</summary>
public sealed class FileMicrocksLastReadingStoresTests : MicrocksLastReadingStoresContractTests
{
    protected override Dictionary<string, string?> Settings() => new() { ["foundry:decisions:directory"] = DecisionsDirectory };

    [Fact]
    public async Task A_document_behind_a_link_is_neither_read_nor_written()
    {
        var outside = Path.Combine(Folder, "outside.json");
        await File.WriteAllTextAsync(outside, "[]", TestContext.Current.CancellationToken);
        Directory.CreateDirectory(Path.Combine(DecisionsDirectory, ".microcks"));
        File.CreateSymbolicLink(Path.Combine(DecisionsDirectory, ".microcks", "apis.json"), outside);

        await Assert.ThrowsAsync<IOException>(() => Start().ApisAsync(TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<IOException>(() => Start().KeepApisAsync([], TestContext.Current.CancellationToken));
    }

    protected override async Task TearTheDocumentsAsync()
    {
        foreach (var file in Directory.GetFiles(Path.Combine(DecisionsDirectory, ".microcks")))
        {
            await File.WriteAllTextAsync(file, "{ torn", TestContext.Current.CancellationToken);
        }
    }
}

/// <summary>The suite on a SQLite database whose schema is the one of the chart's schema project.</summary>
public sealed class SqliteMicrocksLastReadingStoresTests : MicrocksLastReadingStoresContractTests
{
    private readonly string database;

    public SqliteMicrocksLastReadingStoresTests() => database = SqliteSchema.AppliedIn(Folder);

    protected override Task TearTheDocumentsAsync()
    {
        SqliteSchema.Execute(database, TornDocuments);
        return Task.CompletedTask;
    }

    protected override Dictionary<string, string?> Settings() => new()
    {
        ["foundry:storage:mode"] = "sqlite",
        ["foundry:storage:sqlite:path"] = database,
        ["foundry:decisions:directory"] = DecisionsDirectory,
    };
}
