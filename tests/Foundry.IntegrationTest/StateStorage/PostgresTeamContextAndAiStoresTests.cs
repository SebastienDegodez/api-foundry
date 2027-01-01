using System.Globalization;
using Foundry.Application.TeamSpace;
using Foundry.Application.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.UnitTest.StateStorage;

namespace Foundry.IntegrationTest.StateStorage;

/// <summary>
/// The suite of the team context and the AI stores (<see cref="TeamContextAndAiStoresContractTests"/>, linked from
/// Foundry.UnitTest, #618 AC-05, design D8) on a PostgreSQL database of its own for each test, a copy of the one whose schema
/// Atlas applied from the chart's schema project. Beside it, what only a database shared by several replicas can show: the
/// rows land in the database and no file is written, two replicas discarding at once into the last room of a memory keep it
/// within its bound (design D4), and the database holds only the state Foundry produces, never what a person writes.
/// </summary>
public sealed class PostgresTeamContextAndAiStoresTests(PostgresServer postgres) : TeamContextAndAiStoresContractTests, IClassFixture<PostgresServer>, IAsyncLifetime
{
    /// <summary>The bytes the discards of a team space hold at most: the bound of the file mode (16 Mio).</summary>
    private const long MostDiscards = 16 * 1024 * 1024;

    /// <summary>The rounds of a race between two replicas: enough that their transactions overlap.</summary>
    private const int Rounds = 10;

    /// <summary>
    /// The tables of the state Foundry produces, the only ones of the database (AC-05): no contract, example, generation
    /// rule, page nor team setting, which stay in git.
    /// </summary>
    private const string StateTables =
        "agent_calls,agent_cards,agent_steps,agent_uses,ai_calls,ai_outputs,api_assignment_decisions,api_claims,api_contributions,api_deletion_decisions,api_guides,api_operations,api_recette_decisions,api_right_decisions,api_visibility_decisions,automatic_merges,browser_session_keys,browser_sessions,catalogue,catalogue_passes,consumer_notices,contract_audits,contract_changes,contract_evolutions,contract_scores,decisions,delivered_examples,"
        + "divergence_decisions,foundry_schema,microcks_last_reading,microcks_readings,migration_guide_reviews,opened_pull_requests,other_team_validation_decisions,partner_catalogues,partner_companies,partner_decisions,partner_mocks,path_decisions,personal_token_people,personal_token_policy_decisions,personal_tokens,proposals,proposed_contracts,public_catalogue,repeatable_calls,replica_traffic_counts,"
        + "sandbox_repositories,scoring_tasks,sdk_contracts,sdk_repositories,service_end_announcements,space_archive_decisions,space_join_requests,space_role_decisions,summed_traffic_counts,team_memory,team_repository_decisions,team_setups,team_space_decisions,trusted_forge_decisions,trusted_pipeline_decisions,undescribed_contracts";

    private string database = "";
    private string secret = "";

    public async ValueTask InitializeAsync()
    {
        database = await postgres.AppliedDatabaseAsync();
        secret = postgres.SecretOf(database);
    }

    /// <summary>Closes the connections the starts of the test left in their pools, so that the server never runs out of them.</summary>
    public async ValueTask DisposeAsync() =>
        await postgres.ExecuteAsync("foundry", "SELECT count(pg_terminate_backend(pid)) FROM pg_stat_activity WHERE datname = '" + database + "'");

    protected override Dictionary<string, string?> Settings() => new()
    {
        ["foundry:storage:mode"] = "postgresql",
        ["foundry:storage:postgresql:connection-path"] = secret,
        ["foundry:decisions:directory"] = DecisionsDirectory,
    };

    protected override async Task<IReadOnlyList<string>> SetupLinesAsync(TeamSpaceId teamSpace)
    {
        var lines = await postgres.ExecuteAsync(database, "SELECT line FROM team_setups WHERE team_space = '" + teamSpace.Value + "' ORDER BY position");
        return lines.Split('\n', StringSplitOptions.RemoveEmptyEntries);
    }

    [Fact]
    public async Task In_postgresql_mode_the_memory_the_first_launches_and_the_AI_keep_their_rows_in_the_database_and_write_no_file()
    {
        var token = TestContext.Current.CancellationToken;
        var stores = Start();
        await stores.Memory.RecordAsync(Payments, MemoryEntry.Discarded(LearnedValue.Named("currency", "GBP")!), "Inès", token);
        await stores.Setups.RecordAsync(Payments, new SetupAuthor("nadia"), Setup(null), token);
        Assert.True(await stores.Usage.RecordAsync(Payments, Call("POST /refunds", AiCallReason.UnwrittenGaps), token));
        await stores.Outputs.UpdateAsync(Payments, OpenAi, AcmePayments, _ => Outputs(("POST /refunds", "25.00")), token);

        // One row in each table: team_memory, team_setups, ai_calls, ai_outputs.
        Assert.Equal("1,1,1,1", await postgres.ExecuteAsync(database,
            "SELECT concat_ws(',', (SELECT count(*) FROM team_memory), (SELECT count(*) FROM team_setups), (SELECT count(*) FROM ai_calls), "
            + "(SELECT count(*) FROM ai_outputs))"));
        Assert.False(Directory.Exists(DecisionsDirectory), "the memory, the first launches and the AI are kept in the database");
    }

    [Fact]
    public async Task Two_replicas_discarding_into_the_last_room_of_a_memory_keep_it_within_its_bound()
    {
        var token = TestContext.Current.CancellationToken;
        var replicaA = Start().Memory;
        var replicaB = Start().Memory;
        await replicaA.RecordAsync(new TeamSpaceId("probe-team"), Discard(0), "Inès", token);
        var line = long.Parse(await postgres.ExecuteAsync(database, "SELECT octet_length(line) + 1 FROM team_memory WHERE team_space = 'probe-team'"), CultureInfo.InvariantCulture);
        foreach (var round in Enumerable.Range(1, Rounds))
        {
            var team = new TeamSpaceId("team-" + round.ToString(CultureInfo.InvariantCulture));
            // A discard already held fills the room but one line and a half: one more discard fits, not two.
            var filler = MostDiscards - (line * 3 / 2) - 1;
            await postgres.ExecuteAsync(database, "INSERT INTO team_memory (team_space, discarded, line) VALUES ('" + team.Value + "', true, repeat('x', "
                + filler.ToString(CultureInfo.InvariantCulture) + "))");

            var refused = await Task.WhenAll(
                Task.Run(() => RefusedAsync(replicaA, team, 1), token),
                Task.Run(() => RefusedAsync(replicaB, team, 2), token));

            Assert.Equal([false, true], refused.Order());
        }
    }

    [Fact]
    public async Task The_database_holds_only_the_state_Foundry_produces()
    {
        Assert.Equal(StateTables, await postgres.ExecuteAsync(database,
            "SELECT string_agg(table_name, ',' ORDER BY table_name) FROM information_schema.tables WHERE table_schema = 'public'"));
    }

    private static MemoryEntry Discard(int index) =>
        MemoryEntry.Discarded(LearnedValue.Named("currency", "C" + index.ToString("D2", CultureInfo.InvariantCulture))!);

    private static async Task<bool> RefusedAsync(IMemoryJournalGateway memory, TeamSpaceId team, int index)
    {
        try
        {
            await memory.RecordAsync(team, Discard(index), "Inès", TestContext.Current.CancellationToken);
            return false;
        }
        catch (TeamMemoryFullException)
        {
            return true;
        }
    }
}
