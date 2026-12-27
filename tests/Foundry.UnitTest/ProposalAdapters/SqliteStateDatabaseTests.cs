using Foundry.Application.ContractAudits;
using Foundry.Infrastructure.ContractAudits;
using Foundry.Infrastructure.Design;
using Foundry.Infrastructure.Proposal;
using Foundry.Infrastructure.Stores;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Foundry.UnitTest.ProposalAdapters;

/// <summary>
/// The SQLite database of the state beyond the suite both modes share (#617): a missing database stops the start and is
/// never created, the storage mode is read strictly, and a row no version of Foundry wrote reads as absent and is told,
/// whatever the state it keeps.
/// </summary>
public sealed class SqliteStateDatabaseTests : IDisposable
{
    private static readonly TeamSpaceId Payments = new("payments-team");

    private readonly string folder = Directory.CreateTempSubdirectory("foundry-sqlite-state-").FullName;
    private readonly List<string> skipped = [];

    [Fact]
    public void A_missing_database_stops_the_start_and_is_never_created()
    {
        var missing = Path.Combine(folder, "missing.db");

        var refused = Assert.Throws<InvalidOperationException>(() => new SqliteStateDatabase(missing));

        Assert.Contains("schema version none, Foundry expects version 37", refused.Message, StringComparison.Ordinal);
        Assert.False(File.Exists(missing));
    }

    [Theory]
    [InlineData("mysql")]
    [InlineData("SQLite")]
    public void A_storage_mode_Foundry_does_not_know_stops_the_start_naming_its_setting(string mode)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["foundry:storage:mode"] = mode }).Build();

        var refused = Assert.Throws<InvalidOperationException>(() => new ServiceCollection().AddStateStorageModule(configuration));

        Assert.Contains("foundry.storage.mode", refused.Message, StringComparison.Ordinal);
        Assert.Contains("postgresql", refused.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void The_sqlite_mode_without_the_path_of_its_database_stops_the_start_naming_the_setting()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["foundry:storage:mode"] = "sqlite" }).Build();

        var refused = Assert.Throws<InvalidOperationException>(() => new ServiceCollection().AddStateStorageModule(configuration));

        Assert.Contains("foundry.storage.sqlite.path", refused.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_asynchronous_version_read_and_open_reach_the_database_the_schema_applied()
    {
        var database = new SqliteStateDatabase(SqliteSchema.AppliedIn(folder));

        Assert.Equal(SqliteStateDatabase.SchemaVersion.ToString(System.Globalization.CultureInfo.InvariantCulture), await database.VersionAsync(TestContext.Current.CancellationToken));
        await using var connection = await database.OpenAsync(TestContext.Current.CancellationToken);
        Assert.Equal(System.Data.ConnectionState.Open, connection.State);
    }

    [Fact]
    public async Task An_asynchronous_write_in_a_transaction_is_committed_and_read_back()
    {
        var database = new SqliteStateDatabase(SqliteSchema.AppliedIn(folder));
        await using var connection = await database.OpenAsync(TestContext.Current.CancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(TestContext.Current.CancellationToken);

        await SqliteStateDatabase.WriteAsync((SqliteTransaction)transaction,
            "INSERT INTO api_operations (api, version, document) VALUES (@name, @version, @document)",
            TestContext.Current.CancellationToken,
            ("@name", "pastry"), ("@version", "1"), ("@document", "{}"));
        await transaction.CommitAsync(TestContext.Current.CancellationToken);

        using var check = database.Open();
        using var command = check.CreateCommand();
        command.CommandText = "SELECT document FROM api_operations WHERE api = 'pastry'";
        Assert.Equal("{}", command.ExecuteScalar());
    }

    [Fact]
    public async Task Unreadable_rows_read_as_absent_and_are_told()
    {
        var database = new SqliteStateDatabase(SqliteSchema.AppliedIn(folder) is var path ? Garbled(path) : path);
        var contract = new string('a', 64);

        Assert.Null(await new SqliteProposedContractStore(database, skipped.Add).FindAsync(new Domain.Proposal.ProposedContractId(contract), Payments, TestContext.Current.CancellationToken));
        Assert.Empty(await new SqliteProposalStore(database, skipped: skipped.Add).AllInAsync(Payments, TestContext.Current.CancellationToken));
        Assert.Empty(await new SqliteDecisionJournal(database, skipped.Add).DecisionsAsync(Payments, TestContext.Current.CancellationToken));
        Assert.Empty(await new SqliteContractChangeJournal(database, skipped.Add).DeliveriesAsync(Payments, TestContext.Current.CancellationToken));
        var delivered = await new SqliteDeliveredExamplesJournal(database, skipped.Add).JournalAsync(Payments, TestContext.Current.CancellationToken);
        Assert.Empty(delivered.Entries());
        Assert.False(delivered.ReadWhole);
        Assert.Null(await new SqliteMicrocksReadings(database, skipped.Add).ReadAsync(Payments, TestContext.Current.CancellationToken));
        Assert.Empty(await new SqlitePathDecisionJournal(database, skipped.Add).DecisionsAsync(Payments, TestContext.Current.CancellationToken));
        Assert.Equal(new AuditsKept([], null), await new SqliteContractAudits(database, skipped.Add).KeptAsync(Payments, TestContext.Current.CancellationToken));
        Assert.Equal(8, skipped.Count);
    }

    [Fact]
    public async Task A_microcks_reading_is_kept_and_read_back_asynchronously_and_a_row_nobody_wrote_reads_as_absent_and_is_told()
    {
        var token = TestContext.Current.CancellationToken;
        var path = SqliteSchema.AppliedIn(folder);
        var readings = new SqliteMicrocksReadings(new SqliteStateDatabase(path), skipped.Add);
        var at = new DateTimeOffset(2027, 1, 7, 8, 0, 0, TimeSpan.Zero);
        Assert.Null(await readings.ReadAsync(Payments, token));

        await readings.WriteAsync(Payments, new MicrocksReading(at, []), token);
        await readings.WriteAsync(Payments, new MicrocksReading(at.AddDays(1), []), token);

        Assert.Equal(at.AddDays(1), (await readings.ReadAsync(Payments, token))!.ReadAt);
        Assert.Equal(at.AddDays(1), (await readings.ReadAsync(Payments, TestContext.Current.CancellationToken))!.ReadAt);
        Assert.Null(await readings.ReadAsync(new TeamSpaceId("claims-team"), token));
        Assert.Empty(skipped);
        SqliteSchema.Execute(path, "UPDATE microcks_readings SET document = 'not json'");
        Assert.Null(await readings.ReadAsync(Payments, token));
        Assert.Single(skipped);
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        Directory.Delete(folder, recursive: true);
    }

    /// <summary>A row of each state that no version of Foundry wrote.</summary>
    private static string Garbled(string database)
    {
        SqliteSchema.Execute(database,
            "INSERT INTO proposed_contracts (team_space, id, document) VALUES ('payments-team', '" + new string('a', 64) + "', 'not json');"
            + "INSERT INTO proposals (team_space, id, submitted_at, document) VALUES ('payments-team', 'p-1', 0, '{\"id\":\"p-1\"}');"
            + "INSERT INTO decisions (team_space, proposal_id, operation, item_name, decision, reason, reviewer, decided_at) "
            + "VALUES ('payments-team', 'p-1', 'GET /pastry', 'nominal', 'A_LATER_DECISION', '', 'Inès', '2027-01-06T10:00:00Z');"
            + "INSERT INTO contract_changes (team_space, line) VALUES ('payments-team', '{\"change\":\"a-later-change\"}');"
            + "INSERT INTO delivered_examples (team_space, line) VALUES ('payments-team', '{\"line\":\"a-later-line\"}');"
            + "INSERT INTO microcks_readings (team_space, document) VALUES ('payments-team', 'not json');"
            + "INSERT INTO path_decisions (team_space, line) VALUES ('payments-team', '{\"decision\":\"A_LATER_DECISION\",\"pattern\":\"/a\",\"decider\":\"Inès\",\"decidedAt\":\"2027-01-06T10:00:00Z\"}');"
            + "INSERT INTO contract_audits (team_space, document) VALUES ('payments-team', '{\"audits\":[{}]}');");
        return database;
    }
}
