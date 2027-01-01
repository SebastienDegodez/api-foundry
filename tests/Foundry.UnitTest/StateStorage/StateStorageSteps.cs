// Bindings of state-storage.feature: one start of Foundry builds the repositories and gateways of the state from its
// settings, as the composition root does (StateStorageModule.AddStateStorageModule), over a decisions directory and a SQLite
// database of the scenario; a restart builds them again over the same ones. The use cases are built over them as the
// composition root builds them: AcceptProposedContractUseCase, RejectProposedContractUseCase,
// ListProposedContractsUseCase, ListDecisionsUseCase, RetrieveProposalUseCase and ForgetExpiredProposalsUseCase, a clock
// the steps set. The SQLite database is a file whose schema the test applies from the chart's schema project, in place of
// the chart's Atlas Job (the walking skeleton applies it with Atlas). A label of the team space is rendered with the
// product's French labels (MessageBundle). Scenario names start with their number (S1_, S2_).
using Foundry.UnitTest.Authorization;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.Traffic;
using Foundry.Toolkit.Messages;
using Foundry.Infrastructure.Stores;
using Foundry.UnitTest.DecisionJournal;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Reqnroll;
using Aggregate = Foundry.Domain.Proposal.Proposal;

namespace Foundry.UnitTest.StateStorage;

[Binding]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed partial class StateStorageSteps : IDisposable
{
    private const string Date = @"(\d{4}-\d{2}-\d{2})";
    private const string Time = @"(\d{2}:\d{2})";

    /// <summary>The table of the schema that keeps each state, as a scenario names the state.</summary>
    private static readonly Dictionary<string, string> Tables = new()
    {
        ["la version du schéma"] = "foundry_schema",
        ["les propositions"] = "proposals",
        ["les contrats proposés"] = "proposed_contracts",
        ["les décisions"] = "decisions",
        ["le catalogue"] = "catalogue",
        ["les opérations des API"] = "api_operations",
        ["les comptes de trafic des répliques"] = "replica_traffic_counts",
        ["les comptes de trafic additionnés"] = "summed_traffic_counts",
        ["les décisions d'écarts"] = "divergence_decisions",
        ["les changements de contrat"] = "contract_changes",
        ["les exemples livrés"] = "delivered_examples",
        ["les lectures de Microcks"] = "microcks_readings",
        ["la dernière lecture des API de Microcks"] = "microcks_last_reading",
        ["les décisions de chemins"] = "path_decisions",
        ["les audits"] = "contract_audits",
        ["la mémoire des équipes"] = "team_memory",
        ["les mises en place des équipes"] = "team_setups",
        ["les appels à l'IA"] = "ai_calls",
        ["les sorties de l'IA"] = "ai_outputs",
        ["les relectures des guides de migration"] = "migration_guide_reviews",
        ["les avis aux consommateurs"] = "consumer_notices",
        ["les évolutions de contrat proposées"] = "contract_evolutions",
        ["les dates de fin de service des versions"] = "service_end_announcements",
        ["les décisions de visibilité des API"] = "api_visibility_decisions",
        ["les adresses de recette des API"] = "api_recette_decisions",
        ["la vue publique du catalogue"] = "public_catalogue",
        ["les décisions d'ouverture aux partenaires"] = "partner_decisions",
        ["les vues des partenaires"] = "partner_catalogues",
        ["les mocks des partenaires"] = "partner_mocks",
        ["les dépôts bac à sable"] = "sandbox_repositories",
        ["les entreprises partenaires"] = "partner_companies",
        ["les décisions de rôles des espaces"] = "space_role_decisions",
        ["les décisions de droits sur une API"] = "api_right_decisions",
        ["les dépôts des espaces"] = "team_repository_decisions",
        ["les affectations des API"] = "api_assignment_decisions",
        ["les revendications des API"] = "api_claims",
        ["la validation par une autre équipe"] = "other_team_validation_decisions",
        ["les suppressions des API"] = "api_deletion_decisions",
        ["les notes des contrats"] = "contract_scores",
        ["les notes à calculer"] = "scoring_tasks",
        ["les contrats illisibles à noter"] = "undescribed_contracts",
        ["les apports de Foundry et Microcks"] = "api_contributions",
        ["les guides des API"] = "api_guides",
        ["les cartes des agents"] = "agent_cards",
        ["les archivages des espaces"] = "space_archive_decisions",
        ["les décisions sur les espaces"] = "team_space_decisions",
        ["les jetons personnels"] = "personal_tokens",
        ["les dernières lectures des porteurs de jetons"] = "personal_token_people",
        ["les demandes pour rejoindre un espace"] = "space_join_requests",
        ["les forges de confiance"] = "trusted_forge_decisions",
        ["les pipelines de confiance"] = "trusted_pipeline_decisions",
        ["les créations demandées avec une clé"] = "repeatable_calls",
        ["les limites des jetons personnels"] = "personal_token_policy_decisions",
        ["les agents des personnes"] = "agent_steps",
        ["les dernières activités des agents"] = "agent_uses",
        ["les appels des agents"] = "agent_calls",
        ["les clés de la session du navigateur"] = "browser_session_keys",
        ["les sessions du navigateur"] = "browser_sessions",
        ["les dépôts SDK"] = "sdk_repositories",
        ["les contrats suivis par les dépôts SDK"] = "sdk_contracts",
        ["les fusions automatiques"] = "automatic_merges",
        ["les pull requests ouvertes"] = "opened_pull_requests",
    };

    private static readonly MessageBundle French = MessageBundle.For(Language.French);
    private static readonly Reviewer Ines = new("Inès");

    /// <summary>A team space no scenario writes: what a reading gives when the stores hold nothing.</summary>
    private static readonly TeamSpaceId Untouched = new("orders-team");

    /// <summary>The schema of the chart's schema project, copied beside the tests.</summary>
    private static readonly string Schema = Path.Combine(AppContext.BaseDirectory, "StateStorage", "schema", "sqlite", "schema.sql");

    /// <summary>When every proposed contract of these scenarios was proposed: no result reads it.</summary>
    private static readonly DateTimeOffset ProposedAt = At("2027-01-05", "16:00");

    private readonly string folder = Directory.CreateTempSubdirectory("foundry-state-storage-").FullName;
    private readonly MovingClock clock = new(ProposedAt);
    private readonly FixedDecisionClock decisionClock = new();
    private readonly Retentions retentions = new();

    private TeamSpaceId team = new("payments-team");
    private Dictionary<string, string?> settings = [];
    private Foundry? foundry;
    private string? flow;
    private string? database;
    private string? keptFile;
    private byte[]? keptBytes;
    private string? tablesBefore;
    private Exception? refused;
    private IReadOnlyList<string> readings = [];
    private string? nothing;
    private IReadOnlyList<string> tables = [];

    public StateStorageSteps()
    {
        decisionClock.Set(ProposedAt);
    }

    [Given(@"^une instance de Foundry dont le mode de stockage est « (sqlite) »$")]
    public void AnInstanceStoringIn(string mode)
    {
        settings = SettingsOf(mode, NewDatabase(applied: true));
        foundry = Start();
    }

    [Given(@"^un contrat proposé depuis le trafic de ([a-z-]+) dans l'espace ([a-z-]+), accepté par Inès le " + Date + " à " + Time + "$")]
    public async Task AProposedContractAcceptedByInes(string flowName, string teamSpace, string date, string time)
    {
        team = new TeamSpaceId(teamSpace);
        flow = await Propose(foundry!, flowName);
        decisionClock.Set(At(date, time));
        await foundry!.Accept.HandleAsync(new AcceptProposedContractCommand(team, new ProposedContractId(flow), Ines), TestContext.Current.CancellationToken);
    }

    [When(@"^Foundry redémarre sur la même base$")]
    public void FoundryRestarts() => foundry = Start();

    [Then(@"^l'espace d'équipe de ([a-z-]+) montre ce contrat « ([^»]+) »$")]
    public async Task TheTeamSpaceShowsTheContract(string teamSpace, string label)
    {
        var listed = (await foundry!.List.HandleAsync(new ListProposedContractsQuery(new TeamSpaceId(teamSpace)), TestContext.Current.CancellationToken)).Contracts
            .SingleOrDefault(contract => contract.Id == flow);
        Assert.Equal(label, listed is null ? "(no proposed contract " + flow + " listed)" : Label(listed));
    }

    [Given(@"^un répertoire des décisions écrit en mode fichiers, avec un contrat proposé de ([a-z-]+) dans l'espace ([a-z-]+) accepté par Inès le " + Date + " à " + Time + " et sa décision au journal$")]
    public async Task ADecisionsDirectoryWrittenInFiles(string flowName, string teamSpace, string date, string time)
    {
        settings = SettingsOf("file", database: null);
        foundry = Start();
        await AProposedContractAcceptedByInes(flowName, teamSpace, date, time);
    }

    [When(@"^Foundry démarre sans réglage de mode de stockage$")]
    public void FoundryStartsWithoutStorageMode()
    {
        settings.Remove(StateStorageSetting);
        foundry = Start();
    }

    [Then(@"^Foundry tourne en mode « (file) »$")]
    public void FoundryRunsIn(string mode) =>
        Assert.Equal(mode, foundry!.ProposedContracts.GetType().Name.StartsWith("File", StringComparison.Ordinal) ? "file" : foundry.ProposedContracts.GetType().Name);

    [Then(@"^le journal des décisions de ([a-z-]+) garde l'acceptation d'Inès du " + Date + " à " + Time + " sur ce contrat$")]
    public async Task TheJournalKeepsTheAcceptance(string teamSpace, string date, string time)
    {
        var entries = (await foundry!.Decisions.HandleAsync(ListDecisionsQuery.On(new TeamSpaceId(teamSpace), new ProposalId(flow!)), TestContext.Current.CancellationToken)).Entries;
        var entry = Assert.Single(entries);
        Assert.Equal((VerdictKind.Accepted, Ines, At(date, time)), (entry.Decision, entry.Reviewer, entry.DecidedAt));
    }

    [Given(@"^le même jeu de données de ([a-z-]+) écrit en mode « (file) » puis en mode « (sqlite) » : une proposition soumise le " + Date + " à " + Time
        + ", une autre le " + Date + " à " + Time + ", le contrat proposé de ([a-z-]+) accepté par Inès le " + Date + " à " + Time
        + " et le rejet par Inès le " + Date + " à " + Time + " d'un contrat proposé de ([a-z-]+)$")]
    public async Task TheSameDataset(string teamSpace, string fileMode, string sqliteMode, string firstDate, string firstTime, string secondDate,
        string secondTime, string acceptedFlow, string acceptedDate, string acceptedTime, string rejectedDate, string rejectedTime, string rejectedFlow)
    {
        team = new TeamSpaceId(teamSpace);
        foreach (var mode in new[] { fileMode, sqliteMode })
        {
            settings = SettingsOf(mode, mode == "sqlite" ? NewDatabase(applied: true) : null);
            foundry = Start();
            await SubmitAt("p-" + firstTime.Replace(":", "", StringComparison.Ordinal), At(firstDate, firstTime));
            await SubmitAt("p-" + secondTime.Replace(":", "", StringComparison.Ordinal), At(secondDate, secondTime));
            var accepted = await Propose(foundry, acceptedFlow);
            decisionClock.Set(At(acceptedDate, acceptedTime));
            await foundry.Accept.HandleAsync(new AcceptProposedContractCommand(team, new ProposedContractId(accepted), Ines), TestContext.Current.CancellationToken);
            var rejected = await Propose(foundry, rejectedFlow);
            decisionClock.Set(At(rejectedDate, rejectedTime));
            await foundry.Reject.HandleAsync(new RejectProposedContractCommand(team, new ProposedContractId(rejected), Ines, new DecisionReason("legacy")), TestContext.Current.CancellationToken);
        }
    }

    [When(@"^on lit les propositions, les contrats proposés et les décisions de ([a-z-]+) en mode « (file) » puis en mode « (sqlite) »$")]
    public async Task TheDatasetIsReadInBothModes(string teamSpace, string fileMode, string sqliteMode)
    {
        var sqlite = settings;
        settings = SettingsOf(fileMode, database: null);
        var fileReading = await Reading(Start(), new TeamSpaceId(teamSpace));
        settings = sqlite;
        Assert.Equal(sqliteMode, settings[StateStorageSetting]);
        readings = [fileReading, await Reading(Start(), new TeamSpaceId(teamSpace))];
        nothing = await Reading(Start(), Untouched);
    }

    [Then(@"^les deux lectures sont identiques$")]
    public void BothReadingsAreTheSame()
    {
        Assert.Equal(2, readings.Count);
        Assert.NotEqual(nothing, readings[0]);
        Assert.Equal(readings[0], readings[1]);
    }

    [When(@"^on liste les tables de sa base$")]
    public void TheTablesAreListed() => tables = TablesOf(database!).Select(table => table.Name).ToList();

    [Then(@"^chacune range un état que Foundry produit ou la version du schéma : (.+)$")]
    public void EachTableKeepsState(string listed)
    {
        var expected = listed.Split(['«', '»'], StringSplitOptions.TrimEntries).Where((_, index) => index % 2 == 1).Select(state => Tables[state]);
        Assert.Equal(expected.Order(StringComparer.Ordinal), tables.Order(StringComparer.Ordinal));
    }

    [Then(@"^aucune ne range de contrat d'un dépôt, d'exemple d'un dépôt, de règle de génération ni de page Markdown$")]
    public void NoTableKeepsWhatAPersonWrites()
    {
        string[] written = ["contract", "example", "rule", "generator", "page", "markdown", "dictionar", "setting"];
        Assert.DoesNotContain(tables, table => written.Any(word => table.Contains(word, StringComparison.OrdinalIgnoreCase)
            && table is not ("proposed_contracts" or "contract_changes" or "contract_evolutions" or "delivered_examples" or "contract_audits" or "contract_scores" or "sdk_contracts" or "undescribed_contracts")));
    }

    [Given(@"^une instance en mode « (file) » dont le répertoire des décisions garde un contrat proposé de ([a-z-]+) de ([a-z-]+)$")]
    public async Task AFileInstanceKeepingAProposedContract(string mode, string flowName, string teamSpace)
    {
        team = new TeamSpaceId(teamSpace);
        settings = SettingsOf(mode, database: null);
        foundry = Start();
        flow = await Propose(foundry, flowName);
        keptFile = Assert.Single(Directory.GetFiles(Path.Combine(DecisionsDirectory, teamSpace, "proposed-contracts"), "*.json"));
        keptBytes = File.ReadAllBytes(keptFile);
    }

    [When(@"^Malik passe l'instance en mode « (sqlite) » sur une base neuve$")]
    public void MalikSwitchesToSqlite(string mode)
    {
        settings = SettingsOf(mode, NewDatabase(applied: true));
        foundry = Start();
    }

    [Then(@"^l'espace d'équipe de ([a-z-]+) ne montre aucun contrat proposé$")]
    public async Task TheTeamSpaceShowsNoProposedContract(string teamSpace) =>
        Assert.Empty((await foundry!.List.HandleAsync(new ListProposedContractsQuery(new TeamSpaceId(teamSpace)), TestContext.Current.CancellationToken)).Contracts);

    [Then(@"^le fichier du contrat proposé reste sur le volume, inchangé$")]
    public void TheFileStaysUnchanged() => Assert.Equal(keptBytes, File.ReadAllBytes(keptFile!));

    [Given(@"^la rétention de ([a-z-]+) à (\d+) jours, le défaut$")]
    public void TheRetention(string teamSpace, int days)
    {
        team = new TeamSpaceId(teamSpace);
        Assert.Equal(TrafficSettings.Standard().Retention, RetentionPeriod.OfDays(days));
    }

    [Given(@"^une proposition de ([a-z-]+) soumise le " + Date + " à " + Time + " et une autre le " + Date + " à " + Time + "$")]
    public async Task TwoProposals(string teamSpace, string firstDate, string firstTime, string secondDate, string secondTime)
    {
        team = new TeamSpaceId(teamSpace);
        await SubmitAt(ProposalNamed(firstDate, firstTime), At(firstDate, firstTime));
        await SubmitAt(ProposalNamed(secondDate, secondTime), At(secondDate, secondTime));
    }

    [When(@"^la purge passe le " + Date + " à " + Time + "$")]
    public async Task ThePurgeRuns(string date, string time)
    {
        clock.Set(At(date, time));
        await foundry!.Forget.HandleAsync(new ForgetExpiredProposalsCommand(PassId.New()), TestContext.Current.CancellationToken);
    }

    [Then(@"^la proposition du " + Date + " à " + Time + " est oubliée, sa ligne supprimée de la base$")]
    public async Task TheProposalIsForgotten(string date, string time)
    {
        await Assert.ThrowsAsync<ProposalNotFoundException>(() => foundry!.Retrieve.HandleAsync(new RetrieveProposalQuery(new ProposalId(ProposalNamed(date, time)), team), TestContext.Current.CancellationToken));
        Assert.Equal(0L, Scalar(database!, "SELECT count(*) FROM proposals WHERE id = '" + ProposalNamed(date, time) + "'"));
    }

    [Then(@"^la proposition du " + Date + " à " + Time + " reste$")]
    public async Task TheProposalStays(string date, string time) =>
        Assert.NotNull(await foundry!.Retrieve.HandleAsync(new RetrieveProposalQuery(new ProposalId(ProposalNamed(date, time)), team), TestContext.Current.CancellationToken));

    [Given(@"^une instance de Foundry en mode « (sqlite) » dont la base est (au schéma de version 0|sans schéma)$")]
    public void AnInstanceWhoseDatabaseIs(string mode, string state)
    {
        var path = NewDatabase(applied: false);
        Execute(path, state == "sans schéma" ? "PRAGMA user_version = 0" : SchemaVersionDefault().Replace(File.ReadAllText(Schema), "version INTEGER NOT NULL DEFAULT 0"));
        settings = SettingsOf(mode, path);
        tablesBefore = string.Join('\n', TablesOf(path).Select(table => table.Name + ": " + table.Sql));
    }

    [When(@"^Foundry démarre sur cette base$")]
    public void FoundryStarts()
    {
        refused = Record.Exception(() => foundry = Start());
    }

    [Then(@"^il refuse de démarrer en nommant la version trouvée « ([^»]+) » et la version attendue « ([^»]+) »$")]
    public void TheStartIsRefused(string found, string expected)
    {
        Assert.NotNull(refused);
        Assert.Contains("schema version " + found, refused.Message, StringComparison.Ordinal);
        Assert.Contains("expects version " + expected, refused.Message, StringComparison.Ordinal);
    }

    [Then(@"^il ne crée ni ne modifie aucune table de la base$")]
    public void NoTableIsCreatedNorChanged() =>
        Assert.Equal(tablesBefore, string.Join('\n', TablesOf(database!).Select(table => table.Name + ": " + table.Sql)));

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        Directory.Delete(folder, recursive: true);
    }

    private const string StateStorageSetting = "foundry:storage:mode";

    private string DecisionsDirectory => Path.Combine(folder, "decisions");

    private Dictionary<string, string?> SettingsOf(string mode, string? database, string? decisions = null) => new()
    {
        [StateStorageSetting] = mode,
        ["foundry:storage:sqlite:path"] = database,
        ["foundry:decisions:directory"] = decisions ?? DecisionsDirectory,
        ["foundry:team-spaces:directory"] = Path.Combine(folder, "team-spaces"),
    };

    /// <summary>A new SQLite database file of the scenario, its schema applied as the chart's Job applies it, or empty.</summary>
    private string NewDatabase(bool applied)
    {
        database = Path.Combine(folder, "state-" + Guid.NewGuid().ToString("N") + ".db");
        Execute(database, applied ? File.ReadAllText(Schema) : "PRAGMA user_version = 0");
        return database;
    }

    /// <summary>One start of Foundry: the repositories and gateways of its settings, and the use cases over them.</summary>
    private Foundry Start()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        var provider = new ServiceCollection().AddSingleton<TimeProvider>(clock).AddStateStorageModule(configuration).BuildServiceProvider();
        var proposals = provider.GetRequiredService<IProposalRepository>();
        var proposedContracts = provider.GetRequiredService<IProposedContractRepository>();
        var journal = provider.GetRequiredService<IDecisionJournalGateway>();
        return new Foundry(proposals, proposedContracts,
            new AcceptProposedContractUseCase(proposedContracts, journal, decisionClock, Contributor.OfTheTeam),
            new RejectProposedContractUseCase(proposedContracts, journal, decisionClock, Contributor.OfTheTeam),
            new ListProposedContractsUseCase(proposedContracts, Contributor.OfTheTeam),
            new ListDecisionsUseCase(journal, proposals, Contributor.OfTheTeam),
            new ForgetExpiredProposalsUseCase(retentions, provider.GetRequiredService<IKeptProposalsGateway>(), clock),
            RetrieveProposalUseCase.WithAcceptance(proposals, ITeamAcceptanceRules.Denied, Contributor.OfTheTeam, IContractProtocols.CallsOnly));
    }

    /// <summary>The contract proposed from the traffic of that flow, kept: its id is the digest of its document.</summary>
    private async Task<string> Propose(Foundry started, string flowName)
    {
        var document = "openapi: 3.0.3\ninfo: {title: " + flowName + ", version: 1.0.0}\npaths:\n  /webhooks/settlements:\n    post: {}\n";
        var id = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(document)));
        var content = new ProposedContractContent(
            new ProposedFlow(new TrafficFlowName(flowName), new ItemName(flowName + ".openapi.yaml")),
            new ContractStructure(new ProposedOperations([new ProposedOperation(
                new OperationRoute(new RouteMethod("POST"), new RoutePath("/webhooks/settlements")),
                new OperationEvidence(new CallsSeen(12), new ProposedFields([])))]), new DocumentText(document)));
        await started.ProposedContracts.SaveAsync(ProposedContract.Propose(new ProposedContractId(id), team, content, ProposedAt), TestContext.Current.CancellationToken);
        return id;
    }

    private async Task SubmitAt(string id, DateTimeOffset submittedAt)
    {
        clock.Set(submittedAt);
        await foundry!.Proposals.SaveAsync(Aggregate.Submit(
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

    /// <summary>What a team space reads of its state: its proposals in order, its proposed contracts and its decisions.</summary>
    private static async Task<string> Reading(Foundry started, TeamSpaceId teamSpace)
    {
        List<string> proposals = [];
        foreach (var id in (await started.Proposals.AllInAsync(teamSpace, TestContext.Current.CancellationToken)).Select(proposal => IdOf(proposal)))
        {
            proposals.Add(JsonSerializer.Serialize(await started.Retrieve.HandleAsync(new RetrieveProposalQuery(id, teamSpace), TestContext.Current.CancellationToken)));
        }

        var contracts = await started.List.HandleAsync(new ListProposedContractsQuery(teamSpace), TestContext.Current.CancellationToken);
        var decisions = await started.Decisions.HandleAsync(ListDecisionsQuery.Of(teamSpace), TestContext.Current.CancellationToken);
        return string.Join('\n', proposals) + '\n' + JsonSerializer.Serialize(contracts) + '\n' + JsonSerializer.Serialize(decisions);
    }

    private static ProposalId IdOf(Aggregate proposal)
    {
        var recording = new IdRecording();
        proposal.RecordTo(recording);
        return recording.Id!;
    }

    private static string ProposalNamed(string date, string time) => "p-" + date + "-" + time.Replace(":", "", StringComparison.Ordinal);

    private static string Label(ProposedContractSummary listed) => listed.State switch
    {
        Decision.Accepted => French.Required("ui.overview.proposedContracts.acceptedBy", listed.DecidedBy!, Day(listed.DecidedAt!.Value), Hour(listed.DecidedAt.Value)),
        Decision.Rejected => French.Required("ui.overview.proposedContracts.rejectedBy", listed.DecidedBy!, Day(listed.DecidedAt!.Value), Hour(listed.DecidedAt.Value)),
        _ => French.Required("ui.overview.proposedContracts.pending"),
    };

    private static DateTimeOffset At(string date, string time) =>
        DateTimeOffset.Parse(date + "T" + time + ":00Z", CultureInfo.InvariantCulture);

    private static string Day(DateTimeOffset instant) => instant.UtcDateTime.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static string Hour(DateTimeOffset instant) => instant.UtcDateTime.ToString("HH:mm", CultureInfo.InvariantCulture);

    private static void Execute(string path, string sql)
    {
        using var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = path, Pooling = false }.ToString());
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    private static long Scalar(string path, string sql)
    {
        using var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = path, Pooling = false, Mode = SqliteOpenMode.ReadOnly }.ToString());
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        return (long)command.ExecuteScalar()!;
    }

    /// <summary>The tables of the database, with their SQL, the internal ones of SQLite aside.</summary>
    private static List<(string Name, string Sql)> TablesOf(string path)
    {
        using var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = path, Pooling = false, Mode = SqliteOpenMode.ReadOnly }.ToString());
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT name, sql FROM sqlite_schema WHERE type = 'table' AND name NOT LIKE 'sqlite_%' ORDER BY name";
        using var reader = command.ExecuteReader();
        var tables = new List<(string, string)>();
        while (reader.Read())
        {
            tables.Add((reader.GetString(0), reader.GetString(1)));
        }

        return tables;
    }

    [GeneratedRegex(@"version INTEGER NOT NULL DEFAULT [0-9]+")]
    private static partial Regex SchemaVersionDefault();

    private sealed record Foundry(
        IProposalRepository Proposals,
        IProposedContractRepository ProposedContracts,
        AcceptProposedContractUseCase Accept,
        RejectProposedContractUseCase Reject,
        ListProposedContractsUseCase List,
        ListDecisionsUseCase Decisions,
        ForgetExpiredProposalsUseCase Forget,
        RetrieveProposalUseCase Retrieve);

    private sealed class MovingClock(DateTimeOffset now) : TimeProvider
    {
        private DateTimeOffset current = now;

        public void Set(DateTimeOffset time) => current = time;

        public override DateTimeOffset GetUtcNow() => current;
    }

    /// <summary>No team space has settings: each keeps its proposals for the default retention, seven days.</summary>
    private sealed class Retentions : IProposalRetention
    {
        public ValueTask<RetentionPeriod> RetentionOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(RetentionPeriod.DefaultPeriod());
    }

    private sealed class IdRecording : IProposalRecording
    {
        public ProposalId? Id { get; private set; }

        public void Identity(ProposalId id, TeamSpaceId teamSpaceId) => Id = id;

        public void Delivery(ProposedDelivery proposed)
        {
        }

        public void Edited(PullRequestText text)
        {
        }

        public void Approved(DeliveryContent content)
        {
        }

        public void Item(ReviewItemKey key, Provenance provenance, Severity severity, Decision decision)
        {
        }

        public void Notes(IReadOnlyList<ProposalNote> notes)
        {
        }

        public void Notices(IReadOnlyList<Notice> notices)
        {
        }
    }
}
