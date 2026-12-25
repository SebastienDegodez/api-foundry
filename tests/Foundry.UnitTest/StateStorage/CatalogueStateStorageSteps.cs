using Foundry.UnitTest.ApiAssignments;
using Foundry.Application.ContractAudits;
// Bindings of catalogue-state-storage.feature: one start of Foundry builds the repositories and gateways of the state from
// its settings, as the composition root does (AddStateStorageModule), over a decisions directory and a SQLite database of
// the scenario; a restart builds them again over the same ones. The use cases are built over them as the composition root
// builds them: the pass of the catalogue (ProjectCatalogueUseCase, ProjectApiOperationsUseCase, SumTrafficCountsUseCase,
// the divergences counted by CountApiDivergencesUseCase), and the readings (ReadCatalogueUseCase, ReadApiOperationUseCase,
// CountApiDivergencesUseCase). Microcks and the bindings of the teams are the in-memory doubles of CatalogueSources, which
// holds the contract of acme-payments v2.3.0 from tests/Resources/reference/api-operations. The counts of a replica are
// saved as its counting pass saves them, a divergence decision recorded as DecideDivergenceUseCase records it. The summed
// counts are read through their gateway, the port ReadTrafficCountsUseCase reads. The SQLite database is a file whose
// schema the test applies from the chart's schema project, in place of the chart's Atlas Job. Scenario names start with
// their number (S8_, S9_).
using Foundry.Application.Catalogue;
using Foundry.Application.ContractAudits.Published;
using Foundry.Application.Design;
using Foundry.Application.TeamSpace;
using Foundry.Domain.Catalogue;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Domain.Traffic;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.ContractAudits;
using Foundry.Infrastructure.ContractCompatibility;
using Foundry.Infrastructure.Design;
using Foundry.Infrastructure.Stores;
using Foundry.UnitTest.Catalogue;
using Foundry.UnitTest.NominalExamples;
using Foundry.UnitTest.ProposalAdapters;
using Foundry.UnitTest.TrafficCounts;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Reqnroll;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.Json;
using Foundry.UnitTest.Authorization;

namespace Foundry.UnitTest.StateStorage;

[Binding]
[Scope(Tag = "catalogue-state-storage")]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class CatalogueStateStorageSteps : IDisposable
{
    private const string Date = @"(\d{4}-\d{2}-\d{2})";
    private const string Time = @"(\d{2}:\d{2})";

    private static readonly string Contracts = Path.Combine(AppContext.BaseDirectory, "Catalogue", "reference", "api-operations");
    private static readonly StalenessThreshold Threshold = new(TimeSpan.FromDays(7));

    /// <summary>The divergence the counts of the scenario hold: a field of the body the contract does not declare, non-breaking.</summary>
    private static readonly DivergenceKey NotDeclared =
        new(new DivergencePlace("request", new DivergenceField(DivergenceLocation.Body, new FieldPath(["note"]))), DivergenceRule.FieldNotDeclared);

    private readonly string folder = Directory.CreateTempSubdirectory("foundry-catalogue-state-").FullName;
    private readonly CatalogueSources sources = new();
    private readonly InstanceClock clock = new();
    private readonly TeamTrafficSettings retentions = new();

    private Dictionary<string, string?> settings = [];
    private Foundry? foundry;
    private ApiIdentity? api;
    private IReadOnlyList<Reading> readings = [];

    [Given(@"^une instance de Foundry qui range son état en « (sqlite) »$")]
    public void AnInstanceKeepingItsStateIn(string mode)
    {
        settings = SettingsOf(mode);
        foundry = Start();
    }

    [Given(@"^(\S+) v(\S+), de (\S+), vérifiée par une passe du catalogue le " + Date + " à " + Time + "$")]
    public async Task AnApiVerifiedByAPass(string name, string version, string team, string date, string time)
    {
        Import(name, version, team);
        clock.Now = At(date, time);
        await foundry!.Pass();
    }

    [When(@"^Foundry redémarre sur la même base d'état$")]
    public void FoundryRestarts() => foundry = Start();

    [Then(@"^Karim lit au catalogue (\S+) v(\S+) de (\S+), vérifiée le " + Date + " à " + Time + "$")]
    public async Task KarimReadsTheCatalogue(string name, string version, string team, string date, string time)
    {
        var catalogue = await foundry!.Read.HandleAsync(new ReadCatalogueQuery(CatalogueScopeChoice.All, null), TestContext.Current.CancellationToken);
        var card = catalogue.Apis.SingleOrDefault(listed => listed.Api == ApiIdentity.Of(name, version));
        Assert.Equal(
            (name + " v" + version, team, At(date, time)),
            (card is null ? "(no card)" : card.Api.Name.Value + " v" + card.Api.Version.Value,
                string.Join(", ", card?.Owner.Teams.Select(owner => owner.Value) ?? []), catalogue.VerifiedAt));
    }

    [Given(@"^le même état écrit en mode « (file) » puis en mode « (sqlite) » : (\d+) appels de « ([^»]+) » d'(\S+) v(\S+) comptés pour (\S+) le " + Date + " à " + Time
        + @", dont (\d+) écart non cassant accepté par (\S+) le " + Date + " à " + Time + ", puis une passe du catalogue le " + Date + " à " + Time + "$")]
    public async Task TheSameStateWrittenInBothModes(string fileMode, string sqliteMode, int calls, string operation, string name, string version, string team,
        string countedDate, string countedTime, int divergences, string decider, string decidedDate, string decidedTime, string passDate, string passTime)
    {
        Import(name, version, team);
        foreach (var mode in new[] { fileMode, sqliteMode })
        {
            settings = SettingsOf(mode);
            var writing = Start();
            var hour = At(countedDate, countedTime);
            await writing.Counts.SaveAsync(ReplicaTrafficCounts.Recall(new TeamSpaceId(team), new ReplicaId("replica-1"), new CountedReceptions(
                new CountedPeriod(new CountingSince(hour), hour + TimeSpan.FromMinutes(10)),
                HourlyCounts.Of([KeyValuePair.Create(new ApiHour(api!, CountedHour.Of(hour)), ApiTrafficCounts.Of(
                [
                    KeyValuePair.Create<ICountedTraffic, CallCount>(new CountedOperation(new OperationKey(operation)), new CallCount(calls)),
                    KeyValuePair.Create<ICountedTraffic, CallCount>(new CountedDivergence(new OperationKey(operation), NotDeclared), new CallCount(divergences)),
                ]))]))), TestContext.Current.CancellationToken);
            await writing.Divergences.RecordAsync(new TeamSpaceId(team), new DivergenceDecided(
                    new DivergenceVerdict(new DivergenceSubject(api!, new DivergencePoint(new OperationKey(operation), NotDeclared)), DivergenceChoice.RuleIgnored),
                    new DivergenceStamp(new Decider(decider), At(decidedDate, decidedTime))),
                DivergenceDecisionsBound.Standard, _ => true, TestContext.Current.CancellationToken);
            clock.Now = At(passDate, passTime);
            await writing.Pass();
        }
    }

    [When(@"^on lit le catalogue, l'opération « ([^»]+) » d'(\S+), les comptes de trafic et les écarts de (\S+) en mode « (file) » puis en mode « (sqlite) »$")]
    public async Task TheStateIsReadInBothModes(string operation, string name, string team, string fileMode, string sqliteMode)
    {
        var sqlite = settings;
        settings = SettingsOf(fileMode);
        var fileReading = await Start().Reading(new ApiName(name), operation, new TeamSpaceId(team));
        settings = sqlite;
        Assert.Equal(sqliteMode, settings["foundry:storage:mode"]);
        readings = [fileReading, await Start().Reading(new ApiName(name), operation, new TeamSpaceId(team))];
    }

    [Then(@"^les lectures des deux modes sont identiques$")]
    public void BothReadingsAreTheSame()
    {
        Assert.Equal(2, readings.Count);
        Assert.Equal(readings[0].Text, readings[1].Text);
    }

    [Then(@"^dans les deux modes la carte d'(\S+) compte (\d+) écart non cassant, dont (\d+) accepté, vérifié le " + Date + " à " + Time + "$")]
    public void EachModeCountsTheDivergences(string name, int nonBreaking, int accepted, string date, string time) =>
        Assert.All(readings, reading =>
        {
            var card = Assert.Single(reading.Catalogue.Apis, listed => listed.Api.Name.Value == name);
            Assert.Equal((0, nonBreaking, accepted, At(date, time)),
                (card.Divergences.Breaking, card.Divergences.NonBreaking, card.Divergences.Accepted, card.Divergences.CheckedAt));
            // The other readings are not empty either: the page of the operation and the sum of the counts were kept.
            Assert.NotNull(reading.Page?.Operation);
            Assert.NotNull(reading.Summed);
        });

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        Directory.Delete(folder, recursive: true);
    }

    private Dictionary<string, string?> SettingsOf(string mode) => new()
    {
        ["foundry:storage:mode"] = mode,
        ["foundry:storage:sqlite:path"] = mode == "sqlite" ? SqliteSchema.AppliedIn(folder) : null,
        ["foundry:decisions:directory"] = Path.Combine(folder, "decisions-" + mode),
    };

    /// <summary>That API imported in Microcks from a repository bound to that team, Microcks holding its contract.</summary>
    private void Import(string name, string version, string team)
    {
        api = ApiIdentity.Of(name, version);
        sources.Bind(new TeamBinding(new TeamSpaceId(team), new RepositoryScope(Forge.GitHub, team + "/" + name)));
        sources.ImportApi(new ImportedApi(api, [new RepositoryName(Forge.GitHub, team + "/" + name)], []));
        var contract = name + "-" + version + ".yaml";
        sources.Hold(api, new ContractDocument(contract, File.ReadAllText(Path.Combine(Contracts, contract))));
    }

    /// <summary>One start of Foundry: the repositories and gateways of its settings, and the use cases over them.</summary>
    private Foundry Start()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        var provider = new ServiceCollection().AddSingleton<TimeProvider>(clock).AddSingleton<Application.TeamSpace.IInstanceBindings>(sources).AddStateStorageModule(configuration).BuildServiceProvider();
        return new Foundry(
            new Stores(provider.GetRequiredService<ICatalogueStoreGateway>(), provider.GetRequiredService<IApiOperationsStoreGateway>(),
                provider.GetRequiredService<IReplicaTrafficCountsRepository>(), provider.GetRequiredService<ISummedTrafficCountsGateway>(),
                provider.GetRequiredService<IDivergenceDecisionJournalGateway>()),
            sources, retentions, clock);
    }

    private static DateTimeOffset At(string date, string time) => DateTimeOffset.Parse(date + "T" + time + ":00Z", CultureInfo.InvariantCulture);

    /// <summary>The state adapters of one start.</summary>
    private sealed record Stores(
        ICatalogueStoreGateway Catalogue,
        IApiOperationsStoreGateway Operations,
        IReplicaTrafficCountsRepository Counts,
        ISummedTrafficCountsGateway Sums,
        IDivergenceDecisionJournalGateway Divergences);

    /// <summary>What a reading gives: the catalogue opened, and the text of everything read, to compare both modes.</summary>
    private sealed record Reading(CatalogueViewModel Catalogue, ApiOperationViewModel? Page, SummedTrafficCounts? Summed, string Text);

    /// <summary>Foundry as one start composes it over its state adapters, Microcks and the bindings in memory.</summary>
    private sealed class Foundry
    {
        private readonly Stores stores;
        private readonly ProjectCatalogueUseCase project;
        private readonly ProjectApiOperationsUseCase projectOperations;
        private readonly SumTrafficCountsUseCase sum;
        private readonly ApiDivergenceCountsOfDesign divergences;
        private readonly ReadApiOperationUseCase readOperation;
        private readonly TimeProvider clock;

        public Foundry(Stores stores, CatalogueSources sources, ITrafficRetention retentions, TimeProvider clock)
        {
            this.stores = stores;
            this.clock = clock;
            var shapes = new YamlContractShapes();
            divergences = new ApiDivergenceCountsOfDesign(stores.Counts, stores.Divergences, DivergenceDecisionsBound.Default);
            project = new ProjectCatalogueUseCase(
                new DesignServedApiOwnerships(new OwnedApisOfDesign(new OwnedApis(sources, new TeamRepositoryOwners(new TeamSpaceRepositoryOwners(sources)), new InMemoryContractReader(), Assigned.Nothing))),
                new ProposedVersionSourcesReader(
                    sources,
                    new ContractGovernanceVersions(new ContractIdentities(shapes)),
                    new TestDesignImportedContracts(new ImportedContractTextsOfDesign(sources)),
                    new ContractGovernanceCompatibility(new ContractCompatibilities(shapes)),
                    new ContractGovernanceAudits(new ImportedContractAudits(
                        new DesignImportedContractTexts(new ImportedContractTextsOfDesign(sources)), new YamlContractOutlines(),
                            new TeamAuditRuleChoices(new TeamSpaceAuditRules(sources)))),
                    new TestDesignTrafficDivergences(divergences, Threshold)),
                stores.Catalogue,
                clock,
                NoProposedApis.Instance);
            projectOperations = new ProjectApiOperationsUseCase(stores.Catalogue,
                new PublishedContractTexts(new ImportedContractTextsOfDesign(sources), new ContractOperationsDescriptions(new YamlContractDescriptions()), NoEventOperations.Instance),
                stores.Operations,
                new TestDesignOperationTraffic(new OperationTrafficOfDesign(stores.Counts), Threshold), NoExampleRequests.Instance);
            sum = new SumTrafficCountsUseCase(stores.Counts, retentions, stores.Sums, clock);
            Read = new ReadCatalogueUseCase(stores.Catalogue, stores.Operations, Threshold, clock, SignedInUser.MemberOf());
            readOperation = new ReadApiOperationUseCase(stores.Catalogue, stores.Operations, new CatalogueFreshness(Threshold, clock), new Uri("https://microcks.acme.internal"), SignedInUser.MemberOf());
        }

        public ReadCatalogueUseCase Read { get; }

        public IReplicaTrafficCountsRepository Counts => stores.Counts;

        public IDivergenceDecisionJournalGateway Divergences => stores.Divergences;

        /// <summary>One pass of the projection, as the projector of the instance runs it: the catalogue, its operations, the sum of the counts.</summary>
        public async Task Pass()
        {
            await project.HandleAsync(new ProjectCatalogueCommand(PassId.New()), TestContext.Current.CancellationToken);
            await projectOperations.HandleAsync(new ProjectApiOperationsCommand(PassId.New()), TestContext.Current.CancellationToken);
            await sum.HandleAsync(new SumTrafficCountsCommand(PassId.New()), TestContext.Current.CancellationToken);
        }

        /// <summary>The catalogue, the page of that operation, the summed counts and the divergences of the team space, as one text.</summary>
        public async Task<Reading> Reading(ApiName name, string operation, TeamSpaceId team)
        {
            var catalogue = (await Read.HandleAsync(new ReadCatalogueQuery(CatalogueScopeChoice.All, null), TestContext.Current.CancellationToken));
            // The page names an operation by its operationId when the contract gives one: found by its key in the list.
            // An API the catalogue does not list has no page.
            var page = catalogue.Apis.Any(api => api.Api.Name == name)
                ? await readOperation.HandleAsync(new ReadApiOperationQuery(name, (await readOperation.HandleAsync(new ReadApiOperationQuery(name, null), TestContext.Current.CancellationToken)).Operations
                    .FirstOrDefault(summary => summary.Key == operation)?.Operation), TestContext.Current.CancellationToken)
                : null;
            var counted = await divergences.CountSinceAsync(clock.GetUtcNow() - TimeSpan.FromDays(7), TestContext.Current.CancellationToken);
            var summed = await stores.Sums.ReadAsync(team, TestContext.Current.CancellationToken);
            return new Reading(catalogue, page, summed, string.Join('\n',
                JsonSerializer.Serialize(catalogue), JsonSerializer.Serialize(page), JsonSerializer.Serialize(counted), JsonSerializer.Serialize(summed)));
        }
    }
}
