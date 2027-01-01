using Dapper;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.Traffic;
using Foundry.Infrastructure.Proposal;
using Foundry.Infrastructure.Stores;
using Npgsql;
using DocumentText = Foundry.Domain.Proposal.DocumentText;

namespace Foundry.AotCheck;

/// <summary>
/// PostgreSQL through the slim data source of Npgsql and Dapper.AOT, natively (#618, design D1): the version of a schema
/// read from <c>information_schema</c>, an upsert <c>ON CONFLICT</c>, a transaction holding an advisory lock, a full-text
/// search (<c>tsvector @@ tsquery</c>) and a mapped row; then the chart's PostgreSQL schema applied to a database of its own
/// and Foundry's adapters of the state (the proposals, the proposed contracts and the decision journal) writing and reading
/// it back through the file of its connection URI. Against the server whose libpq URI <c>FOUNDRY_AOT_CHECK_POSTGRESQL</c> gives,
/// a role allowed to create a database; without it the publication alone is checked, the native run skipped.
/// </summary>
internal static class PostgresChecks
{
    public const string Variable = "FOUNDRY_AOT_CHECK_POSTGRESQL";

    /// <summary>Whether a server is given to run the checks against.</summary>
    public static bool Given => !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(Variable));

    public static async Task NpgsqlAndDapperAot()
    {
        await using var source = new NpgsqlSlimDataSourceBuilder(ConnectionString(Uri())).Build();
        await using var connection = await source.OpenConnectionAsync(CheckToken.Token);
        await connection.ExecuteAsync("CREATE TEMPORARY TABLE apis (name text PRIMARY KEY, team text NOT NULL, calls bigint NOT NULL DEFAULT 4, "
            + "description text NOT NULL)");
        var version = await connection.QuerySingleAsync<string>("SELECT column_default FROM information_schema.columns "
            + "WHERE table_name = 'apis' AND column_name = 'calls'");
        Assert.That(version == "4", "the default of a column is not read from information_schema: " + version);
        await using (var transaction = await connection.BeginTransactionAsync(CheckToken.Token))
        {
            await using var command = new NpgsqlCommand("SELECT pg_advisory_xact_lock(@rows, hashtext(@team)); "
                + "INSERT INTO apis (name, team, calls, description) VALUES (@name, @team, 1, 'Commandes et paiements') "
                + "ON CONFLICT (name) DO UPDATE SET calls = apis.calls + 1", connection, transaction);
            command.Parameters.AddWithValue("rows", 1);
            command.Parameters.AddWithValue("team", "payments");
            command.Parameters.AddWithValue("name", "order-api");
            await command.ExecuteNonQueryAsync(CheckToken.Token);
            await command.ExecuteNonQueryAsync(CheckToken.Token);
            await transaction.CommitAsync(CheckToken.Token);
        }

        var rows = (await connection.QueryAsync<ApiRow>("SELECT name AS Name, team AS Team, calls AS Calls FROM apis WHERE team = @team",
            new { team = "payments" })).ToList();
        Assert.That(rows.Count == 1 && rows[0].Calls == 2, "the upsert in a transaction under an advisory lock");
        Assert.That(await connection.ExecuteScalarAsync<long>("SELECT count(*) FROM apis WHERE to_tsvector('simple', description) "
            + "@@ plainto_tsquery('simple', @words)", new { words = "paiements" }) == 1, "full-text search missed a row");
    }

    public static async Task FoundryState(string root)
    {
        var uri = Uri();
        var database = "foundry_aot_check_" + Guid.NewGuid().ToString("N");
        var folder = Directory.CreateTempSubdirectory("foundry-postgresql-aot-check-").FullName;
        await using var server = new NpgsqlSlimDataSourceBuilder(ConnectionString(uri)).Build();
        await Run(server, "CREATE DATABASE " + database);
        try
        {
            var builder = new NpgsqlConnectionStringBuilder(ConnectionString(uri)) { Database = database };
            await using (var created = new NpgsqlSlimDataSourceBuilder(builder.ConnectionString).Build())
            {
                await Run(created, Repository.Read(root, "deploy/helm/foundry/schema/postgresql/schema.sql"));
            }

            var file = Path.Combine(folder, "connection-uri");
            await File.WriteAllTextAsync(file, new UriBuilder(uri) { Path = "/" + database }.Uri.AbsoluteUri);
            await using var state = new PostgresStateDatabase(file);
            await ProposalsAsync(state);
        }
        finally
        {
            NpgsqlConnection.ClearAllPools();
            await Run(server, "DROP DATABASE " + database + " WITH (FORCE)");
            Directory.Delete(folder, recursive: true);
        }
    }

    private static async Task ProposalsAsync(PostgresStateDatabase database)
    {
        var team = new TeamSpaceId("payments-team");
        var proposal = Proposal.Submit(new ProposalId("proposal-1"), team,
            new ProposedContent(new ProposalSubject(ApiIdentity.Of("API Pastry", "2.0"), new FileStem("api-pastry-2.0")),
                new ProposedFiles([new ProposedFile("examples/api-pastry-2.0.examples.yaml", "kind: APIExamples")]), new CoverageReport([])),
            [ReviewItem.Pending(new ReviewItemKey(new OperationKey("GET /pastry"), new ItemName("nominal")), new Provenance("nominal"))]);
        var proposals = new PostgresProposalStore(database);
        await proposals.SaveAsync(proposal, CheckToken.Token);
        var kept = await new PostgresProposalStore(database).FindAsync(new ProposalId("proposal-1"), team, CheckToken.Token);
        Assert.That(kept is not null && kept.PendingCount() == 1, "the PostgreSQL store did not give the proposal back");
        await AutomaticMergeChecks.KeptByAsync(new DatabaseAutomaticMerges(database), team);
        await OpenedPullRequestChecks.KeptByAsync(new DatabaseOpenedPullRequests(database), team);
        var decided = new ProposalItemDecided(new DecidedItem(new ProposalId("proposal-1"), new ReviewItemKey(new OperationKey("GET /pastry"), new ItemName("nominal"))),
            new Ruling(Verdict.Accepted(), new DecisionStamp(new Reviewer("Inès"), DateTimeOffset.UnixEpoch)));
        await new PostgresDecisionJournal(database).RecordAsync(team, decided, CheckToken.Token);
        Assert.That((await new PostgresDecisionJournal(database).DecisionsAsync(team, CheckToken.Token)).SequenceEqual([decided]), "the PostgreSQL journal did not give the decision back");
        var document = "openapi: 3.0.3\ninfo: {title: payment-webhooks, version: 1.0.0}\n";
        var id = new ProposedContractId(Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(document))));
        await new PostgresProposedContractStore(database).SaveAsync(ProposedContract.Propose(id, team,
            new ProposedContractContent(new ProposedFlow(new TrafficFlowName("payment-webhooks"), new ItemName("payment-webhooks.openapi.yaml")),
                new ContractStructure(new ProposedOperations([]), new DocumentText(document))), DateTimeOffset.UnixEpoch), CheckToken.Token);
        var contracts = new PostgresProposedContractStore(database);
        Assert.That(await contracts.FindAsync(id, team, CheckToken.Token) is not null && (await contracts.AllInAsync(team, CheckToken.Token)).Count == 1
            && (await contracts.TeamSpacesAsync(CheckToken.Token)).SequenceEqual([team]), "the PostgreSQL store did not give the proposed contract back");
        Assert.That((await proposals.TeamSpacesAsync(CheckToken.Token)).SequenceEqual([team]) && (await proposals.AllInAsync(team, CheckToken.Token)).Count == 1,
            "the PostgreSQL store did not list the proposal");
        await proposals.ForgetSubmittedBeforeAsync(team, DateTimeOffset.MaxValue, CheckToken.Token);
        Assert.That((await proposals.AllInAsync(team, CheckToken.Token)).Count == 0, "the PostgreSQL store did not forget the proposal");
    }

    private static Uri Uri() => new(Environment.GetEnvironmentVariable(Variable)!);

    /// <summary>The Npgsql settings of the URI, through the conversion Foundry applies to the file of its Secret.</summary>
    private static string ConnectionString(Uri uri)
    {
        var folder = Directory.CreateTempSubdirectory("foundry-postgresql-uri-").FullName;
        try
        {
            var file = Path.Combine(folder, "connection-uri");
            File.WriteAllText(file, uri.AbsoluteUri);
            return PostgresConnectionUri.Read(file);
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    private static async Task Run(NpgsqlDataSource source, string sql)
    {
        await using var command = source.CreateCommand(sql);
        await command.ExecuteNonQueryAsync(CheckToken.Token);
    }

    internal sealed class ApiRow
    {
        public string Name { get; set; } = "";

        public string Team { get; set; } = "";

        public long Calls { get; set; }
    }
}
