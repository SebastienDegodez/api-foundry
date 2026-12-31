using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Foundry.IntegrationTest.Catalogue;
using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.Traffic;
using Foundry.Infrastructure.Stores;
using Foundry.UnitTest.Authorization;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Aggregate = Foundry.Domain.Proposal.Proposal;

namespace Foundry.IntegrationTest.StateStorage;

/// <summary>
/// The same dataset of payments-team written then read in the three storage modes (#618, AC-05, PRD of the portal §12),
/// through the use cases of Proposal and decision built, as the composition root builds them, over the repositories and
/// gateways a start of Foundry builds from <c>foundry.storage.mode</c> (<see cref="StateStorageModule"/>): the files of
/// the decisions directory, a SQLite database holding the chart's schema, and a PostgreSQL database (Testcontainers) whose
/// schema Atlas applied from the chart's schema project. Declared gap of the test plan: a real PostgreSQL, hence here and
/// not in a Gherkin binding of Foundry.UnitTest (AGENTS.md, test placement rules). The proposals are submitted and the
/// contracts proposed through their repositories, as the dataset of the scenario is given; the decisions and every reading
/// go through the use cases.
/// </summary>
public sealed class PostgresStateReadingsTest(PostgresServer postgres) : IClassFixture<PostgresServer>, IDisposable
{
    private static readonly Reviewer Ines = new("Inès");

    /// <summary>The schema of the chart's schema project, copied beside the tests.</summary>
    private static readonly string SqliteSchema = Path.Combine(AppContext.BaseDirectory, "StateStorage", "schema", "sqlite", "schema.sql");

    /// <summary>When every proposed contract of the dataset was proposed: no result reads it.</summary>
    private static readonly DateTimeOffset ProposedAt = At("2027-01-05", "16:00");

    private readonly string folder = Directory.CreateTempSubdirectory("foundry-state-readings-").FullName;
    private readonly MovingClock clock = new(ProposedAt);
    private readonly DecisionClock decisionClock = new();
    private readonly TeamSpaceId team = new("payments-team");

    // S2_Les propositions, les contrats proposés et les décisions de payments-team se lisent à l'identique en mode file, sqlite et postgresql
    [Fact]
    public async Task S2_the_proposals_proposed_contracts_and_decisions_of_payments_team_read_the_same_in_file_sqlite_and_postgresql_modes()
    {
        List<string> readings = [];
        foreach (var mode in new[] { "file", "sqlite", "postgresql" })
        {
            var settings = await SettingsOf(mode);
            var written = await WriteTheDataset(Start(settings));
            readings.Add(mode + ":\n" + written + await Reading(Start(settings)));
        }

        Assert.Equal(
            [readings[0], readings[0].Replace("file:", "sqlite:", StringComparison.Ordinal), readings[0].Replace("file:", "postgresql:", StringComparison.Ordinal)],
            readings);
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        Directory.Delete(folder, recursive: true);
    }

    /// <summary>
    /// The dataset of the scenario: a proposal submitted on 2027-01-05 at 09:00, another at 09:30, the proposed contract of
    /// payment-webhooks accepted by Inès on 2027-01-06 at 10:00 and Inès' rejection on 2027-01-06 at 10:05 of a proposed
    /// contract of legacy-batch. What each decision answered, kept or refused, is part of the reading.
    /// </summary>
    private async Task<string> WriteTheDataset(Foundry foundry)
    {
        await SubmitAt(foundry, "p-0900", At("2027-01-05", "09:00"));
        await SubmitAt(foundry, "p-0930", At("2027-01-05", "09:30"));
        var accepted = await Propose(foundry, "payment-webhooks");
        decisionClock.Set(At("2027-01-06", "10:00"));
        var acceptance = await Answer(() => foundry.Accept.HandleAsync(new AcceptProposedContractCommand(team, new ProposedContractId(accepted), Ines),
            TestContext.Current.CancellationToken));
        var rejected = await Propose(foundry, "legacy-batch");
        decisionClock.Set(At("2027-01-06", "10:05"));
        var rejection = await Answer(() => foundry.Reject.HandleAsync(new RejectProposedContractCommand(team, new ProposedContractId(rejected), Ines,
            new DecisionReason("legacy")), TestContext.Current.CancellationToken));
        return "acceptance: " + acceptance + "\nrejection: " + rejection + "\n";
    }

    /// <summary>What payments-team reads of its state through the use cases: its proposals, its proposed contracts, each one, and its decisions.</summary>
    private async Task<string> Reading(Foundry foundry)
    {
        var token = TestContext.Current.CancellationToken;
        StringBuilder reading = new();
        foreach (var proposal in new[] { "p-0900", "p-0930" })
        {
            reading.Append(proposal).Append(": ").AppendLine(await Read(() => foundry.RetrieveProposal.HandleAsync(new RetrieveProposalQuery(new ProposalId(proposal), team), token)));
        }

        reading.Append("proposed contracts: ").AppendLine(await Read(() => foundry.ListProposedContracts.HandleAsync(new ListProposedContractsQuery(team), token)));
        foreach (var flow in new[] { "payment-webhooks", "legacy-batch" })
        {
            reading.Append(flow).Append(": ").AppendLine(await Read(() => foundry.RetrieveContract.HandleAsync(new RetrieveProposedContractQuery(team, IdOf(flow)), token)));
        }

        reading.Append("decisions: ").AppendLine(await Read(() => foundry.Decisions.HandleAsync(ListDecisionsQuery.Of(team), token)));
        return reading.ToString();
    }

    /// <summary>The settings of a start in that mode, on a store of this test: a decisions directory, a SQLite file or a PostgreSQL database.</summary>
    private async Task<Dictionary<string, string?>> SettingsOf(string mode)
    {
        var decisions = Path.Combine(folder, mode, "decisions");
        Dictionary<string, string?> settings = new() { ["foundry:storage:mode"] = mode, ["foundry:decisions:directory"] = decisions };
        if (mode == "sqlite")
        {
            var database = Path.Combine(folder, "state.db");
            using var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = database, Pooling = false }.ToString());
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = await File.ReadAllTextAsync(SqliteSchema, TestContext.Current.CancellationToken);
            command.ExecuteNonQuery();
            settings["foundry:storage:sqlite:path"] = database;
        }
        else if (mode == "postgresql")
        {
            settings["foundry:storage:postgresql:connection-path"] = postgres.SecretOf(await postgres.AppliedDatabaseAsync());
        }

        return settings;
    }

    /// <summary>One start of Foundry: the repositories and gateways of its settings, and the use cases over them.</summary>
    private Foundry Start(Dictionary<string, string?> settings)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        var provider = new ServiceCollection().AddSingleton<TimeProvider>(clock).AddStateStorageModule(configuration).BuildServiceProvider();
        var proposals = provider.GetRequiredService<IProposalRepository>();
        var proposedContracts = provider.GetRequiredService<IProposedContractRepository>();
        var journal = provider.GetRequiredService<IDecisionJournalGateway>();
        return new Foundry(proposals, proposedContracts,
            new AcceptProposedContractUseCase(proposedContracts, journal, decisionClock, Users.MemberOf(team.Value)),
            new RejectProposedContractUseCase(proposedContracts, journal, decisionClock, Users.MemberOf(team.Value)),
            new ListProposedContractsUseCase(proposedContracts, Contributor.OfTheTeam),
            new RetrieveProposedContractUseCase(proposedContracts, Contributor.OfTheTeam),
            new ListDecisionsUseCase(journal, proposals, Contributor.OfTheTeam),
            RetrieveProposalUseCase.WithAcceptance(proposals, ITeamAcceptanceRules.Denied, Contributor.OfTheTeam, IContractProtocols.CallsOnly));
    }

    private async Task SubmitAt(Foundry foundry, string id, DateTimeOffset submittedAt)
    {
        clock.Set(submittedAt);
        await foundry.Proposals.SaveAsync(Aggregate.Submit(
            new ProposalId(id),
            team,
            new ProposedContent(
                new ProposalSubject(ApiIdentity.Of("API Pastry", "2.0"), new FileStem("api-pastry-2.0")),
                new ProposedFiles([new ProposedFile("examples/api-pastry-2.0.examples.yaml", "kind: APIExamples")]),
                new CoverageReport([])),
            [ReviewItem.Pending(new ReviewItemKey(new OperationKey("GET /pastry"), new ItemName("nominal")), new Provenance("nominal"))],
            [],
            []), TestContext.Current.CancellationToken);
    }

    /// <summary>The contract proposed from the traffic of that flow, kept: its id is the digest of its document.</summary>
    private async Task<string> Propose(Foundry foundry, string flow)
    {
        var content = new ProposedContractContent(
            new ProposedFlow(new TrafficFlowName(flow), new ItemName(flow + ".openapi.yaml")),
            new ContractStructure(new ProposedOperations([new ProposedOperation(
                new OperationRoute(new RouteMethod("POST"), new RoutePath("/webhooks/settlements")),
                new OperationEvidence(new CallsSeen(12), new ProposedFields([])))]), new DocumentText(Document(flow))));
        await foundry.ProposedContracts.SaveAsync(ProposedContract.Propose(new ProposedContractId(IdOf(flow)), team, content, ProposedAt), TestContext.Current.CancellationToken);
        return IdOf(flow);
    }

    private static string Document(string flow) => "openapi: 3.0.3\ninfo: {title: " + flow + ", version: 1.0.0}\npaths:\n  /webhooks/settlements:\n    post: {}\n";

    private static string IdOf(string flow) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(Document(flow))));

    /// <summary>What a decision answered: kept, or the refusal it raised.</summary>
    private static async Task<string> Answer(Func<Task> decide)
    {
        var refusal = await Record.ExceptionAsync(decide);
        return refusal is null ? "kept" : "refused (" + refusal.GetType().Name + ")";
    }

    /// <summary>What a reading answered, as JSON, or the refusal it raised.</summary>
    private static async Task<string> Read<T>(Func<Task<T>> read)
    {
        try
        {
            return JsonSerializer.Serialize(await read());
        }
        catch (Exception refusal) when (refusal is not OperationCanceledException)
        {
            return "refused (" + refusal.GetType().Name + ")";
        }
    }

    private static DateTimeOffset At(string date, string time) =>
        DateTimeOffset.Parse(date + "T" + time + ":00Z", CultureInfo.InvariantCulture);

    private sealed record Foundry(
        IProposalRepository Proposals,
        IProposedContractRepository ProposedContracts,
        AcceptProposedContractUseCase Accept,
        RejectProposedContractUseCase Reject,
        ListProposedContractsUseCase ListProposedContracts,
        RetrieveProposedContractUseCase RetrieveContract,
        ListDecisionsUseCase Decisions,
        RetrieveProposalUseCase RetrieveProposal);

    private sealed class MovingClock(DateTimeOffset now) : TimeProvider
    {
        private DateTimeOffset current = now;

        public void Set(DateTimeOffset time) => current = time;

        public override DateTimeOffset GetUtcNow() => current;
    }

    private sealed class DecisionClock : IDecisionClock
    {
        private DateTimeOffset now = ProposedAt;

        public void Set(DateTimeOffset time) => now = time;

        public DateTimeOffset Now() => now;
    }
}
