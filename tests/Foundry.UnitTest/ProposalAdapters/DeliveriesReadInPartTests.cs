using Foundry.Application.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Proposal;
using Foundry.Infrastructure.Stores;

namespace Foundry.UnitTest.ProposalAdapters;

/// <summary>
/// A journal of the deliveries tells whether every line of it was read: without a journal it is whole, with a line no version of
/// Foundry wrote it is read in part, on files as in SQLite (PostgreSQL is in Foundry.IntegrationTest).
/// </summary>
public sealed class DeliveriesReadInPartTests : IDisposable
{
    private const string LaterLine = "{\"line\":\"a-later-line\"}";

    private static readonly TeamSpaceId Payments = new("payments-team");

    private readonly string folder = Directory.CreateTempSubdirectory("foundry-deliveries-in-part-").FullName;
    private readonly List<string> skipped = [];

    [Fact]
    public async Task On_files_a_line_that_cannot_be_read_is_told()
    {
        var journal = new FileDeliveredExamplesJournal(folder, skipped.Add);
        Assert.True(await ReadWhole(journal));

        Directory.CreateDirectory(Path.Combine(folder, Payments.Value));
        await File.WriteAllTextAsync(Path.Combine(folder, Payments.Value, "delivered-examples.jsonl"), LaterLine + "\n", TestContext.Current.CancellationToken);

        Assert.False(await ReadWhole(journal));
        Assert.Single(skipped);
    }

    [Fact]
    public async Task In_sqlite_a_row_that_cannot_be_read_is_told()
    {
        var path = SqliteSchema.AppliedIn(folder);
        var journal = new SqliteDeliveredExamplesJournal(new SqliteStateDatabase(path), skipped.Add);
        Assert.True(await ReadWhole(journal));

        SqliteSchema.Execute(path, "INSERT INTO delivered_examples (team_space, line) VALUES ('payments-team', '" + LaterLine + "')");

        Assert.False(await ReadWhole(journal));
        Assert.Single(skipped);
    }

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        Directory.Delete(folder, recursive: true);
    }

    private static async Task<bool> ReadWhole(IDeliveredExamplesJournalGateway journal) =>
        (await journal.JournalAsync(Payments, TestContext.Current.CancellationToken)).ReadWhole;
}
