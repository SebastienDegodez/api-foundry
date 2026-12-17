using Foundry.Application.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.UnitTest.ProposalAdapters;
using Microsoft.Data.Sqlite;

namespace Foundry.UnitTest.StateStorage;

/// <summary>The suite on the files of <c>foundry.decisions.directory</c>, the default mode.</summary>
public sealed class FileTeamContextAndAiStoresTests : TeamContextAndAiStoresContractTests
{
    protected override Dictionary<string, string?> Settings() => new() { ["foundry:decisions:directory"] = DecisionsDirectory };

    protected override Task<IReadOnlyList<string>> SetupLinesAsync(TeamSpaceId teamSpace) =>
        Task.FromResult<IReadOnlyList<string>>(File.ReadAllLines(Path.Combine(DecisionsDirectory, teamSpace.Value, "setups.jsonl")));
}

/// <summary>The suite on a SQLite database whose schema is the one of the chart's schema project: nothing goes to the decisions directory.</summary>
public sealed class SqliteTeamContextAndAiStoresTests : TeamContextAndAiStoresContractTests
{
    private readonly string database;

    public SqliteTeamContextAndAiStoresTests()
    {
        database = SqliteSchema.AppliedIn(Folder);
    }

    [Fact]
    public async Task Nothing_of_the_team_context_nor_of_the_AI_is_written_in_the_decisions_directory()
    {
        var token = TestContext.Current.CancellationToken;
        var stores = Start();
        await stores.Memory.RecordAsync(new TeamSpaceId("payments-team"), MemoryEntry.Discarded(LearnedValue.Named("currency", "GBP")!), "Inès", token);
        await stores.Setups.RecordAsync(new TeamSpaceId("payments-team"), new SetupAuthor("nadia"), new TeamSetup(
            new ContractSource(new RepositoryName(Forge.GitHub, "payments/order-api"), new ContractFilePattern("**/openapi.yaml")),
            new DeliveryPlan(DeliveryChannel.Zip, null)), token);
        Assert.True(await stores.Usage.RecordAsync(new TeamSpaceId("payments-team"),
            new AiCalled(new AiProvider("openai"), "gpt-4o-mini", "gap-filling", "POST /refunds", new AiScore(1, 1)), token));
        await stores.Outputs.UpdateAsync(new TeamSpaceId("payments-team"), new AiProvider("openai"), ApiIdentity.Of("acme-payments", "2.3.0"),
            _ => new WrittenAiOutputs([]), token);

        Assert.False(Directory.Exists(DecisionsDirectory));
    }

    protected override Dictionary<string, string?> Settings() => new()
    {
        ["foundry:storage:mode"] = "sqlite",
        ["foundry:storage:sqlite:path"] = database,
        ["foundry:decisions:directory"] = DecisionsDirectory,
    };

    protected override Task<IReadOnlyList<string>> SetupLinesAsync(TeamSpaceId teamSpace) => Task.FromResult<IReadOnlyList<string>>(SetupLines(teamSpace));

    private List<string> SetupLines(TeamSpaceId teamSpace)
    {
        using var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = database, Pooling = false }.ToString());
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT line FROM team_setups WHERE team_space = $team ORDER BY position";
        command.Parameters.AddWithValue("$team", teamSpace.Value);
        using var reader = command.ExecuteReader();
        var lines = new List<string>();
        while (reader.Read())
        {
            lines.Add(reader.GetString(0));
        }

        return lines;
    }
}
