// Bindings of state-storage.feature for the stores of StoresModule (#617, AC-04): one start builds them from its
// settings, as the composition root does (StoresModule.AddStoresModule), over the decisions directory and the SQLite
// database of the scenario; each family of state is read through its list use case: ListContractChanges,
// ListDeliveredExamples (with the last reading of Microcks), ListPathPatterns (its journal) and ListContractAudits with
// RetrieveContractAudit. Their other collaborators (contract sources, traffic, dictionaries, ownership) are the
// in-memory doubles of the unit tests, empty: these scenarios read only the stored state.
using Foundry.UnitTest.Authorization;
using System.Globalization;
using System.Text.Json;
using Foundry.Application.ContractAudits;
using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Application.TeamSpace;
using Foundry.Application.Traffic;
using Foundry.Domain.Contract;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ContractAudits;
using Foundry.Infrastructure.Design;
using Foundry.Infrastructure.Stores;
using Foundry.UnitTest.ContractAudits;
using Foundry.UnitTest.ContractTrafficCoverage;
using Foundry.UnitTest.NominalExamples;
using Foundry.UnitTest.PathPatternDecisions;
using Foundry.UnitTest.TrafficReception;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Reqnroll;
using ContractChange = Foundry.Domain.Proposal.ContractChange;
using PullRequestState = Foundry.Domain.Proposal.PullRequestState;

namespace Foundry.UnitTest.StateStorage;

public sealed partial class StateStorageSteps
{
    private const string Prefix = @"^le même jeu de données de ([a-z-]+) écrit en mode « (file) » puis en mode « (sqlite) » : ";
    private const string Repository = "paiements/acme-payments";

    /// <summary>The contract of the audited file: « POST /payments » without an error response.</summary>
    private const string AuditedDocument = "openapi: 3.0.3\ninfo:\n  title: acme-payments\n  version: '2.3.0'\npaths:\n  /payments:\n"
        + "    post:\n      responses:\n        '201':\n          description: Created\n";

    [Given(Prefix + "la correction du contrat (\\S+) livrée par (\\S+) dans la PR ([0-9]+) le " + Date + " à " + Time
        + " et sa mise à jour livrée par (\\S+) dans la PR ([0-9]+) le " + Date + " à " + Time + "$")]
    public async Task TheSameContractChanges(string teamSpace, string fileMode, string sqliteMode, string file, string corrector, string correction,
        string correctedDate, string correctedTime, string updater, string update, string updatedDate, string updatedTime)
    {
        foreach (var stores in BothModes(teamSpace, fileMode, sqliteMode))
        {
            await stores.ContractChanges.RecordAsync(team, Change(ContractChange.Correction, file, correction, corrector, At(correctedDate, correctedTime)), TestContext.Current.CancellationToken);
            await stores.ContractChanges.RecordAsync(team, Change(ContractChange.Update, file, update, updater, At(updatedDate, updatedTime)), TestContext.Current.CancellationToken);
        }
    }

    [Given(Prefix + "l'exemple ([a-z0-9-]+) de l'opération (\\S+) d'([a-z-]+) ([0-9.]+) relu par (\\S+), livré par la PR ([0-9]+) ouverte le " + Date + " à " + Time
        + " et fusionnée le " + Date + " à " + Time + ", importé dans Microcks à la lecture du " + Date + " à " + Time + "$")]
    public async Task TheSameDeliveredExample(string teamSpace, string fileMode, string sqliteMode, string example, string operation, string api, string version,
        string reviewer, string number, string openedDate, string openedTime, string mergedDate, string mergedTime, string readDate, string readTime)
    {
        var subject = new ExampleSubject(ApiIdentity.Of(api, version), new ReviewItemKey(new OperationKey(operation), new ItemName(example)));
        foreach (var stores in BothModes(teamSpace, fileMode, sqliteMode))
        {
            await stores.DeliveredExamples.RecordAsync(team, Opened(subject, reviewer, number, At(openedDate, openedTime)), TestContext.Current.CancellationToken);
            await stores.DeliveredExamples.SettleAsync(team, new PullRequestSettled(new PullRequestAddress(PullRequestOf(number)),
                new PullRequestSettlement(PullRequestState.Merged, At(mergedDate, mergedTime))), TestContext.Current.CancellationToken);
            var readAt = At(readDate, readTime);
            await stores.MicrocksReadings.WriteAsync(team, new MicrocksReading(readAt,
                [new ExampleReading(subject, new ExampleInMicrocks(new ImportState(MicrocksImport.Imported, null), new LastTest(TestOutcome.Passed, readAt)))]), TestContext.Current.CancellationToken);
        }
    }

    [Given(Prefix + "le chemin (\\S+) confirmé par (\\S+) le " + Date + " à " + Time + " et (\\S+) corrigé en (\\S+) par (\\S+) le " + Date + " à " + Time + "$")]
    public async Task TheSamePathDecisions(string teamSpace, string fileMode, string sqliteMode, string confirmed, string confirmer, string confirmedDate,
        string confirmedTime, string proposed, string corrected, string corrector, string correctedDate, string correctedTime)
    {
        foreach (var stores in BothModes(teamSpace, fileMode, sqliteMode))
        {
            await stores.PathDecisions.RecordAsync(team, new PathPatternDecided(new PathConfirmation(Pattern(confirmed)),
                new PathDecisionStamp(new Decider(confirmer), At(confirmedDate, confirmedTime))), TestContext.Current.CancellationToken);
            await stores.PathDecisions.RecordAsync(team, new PathPatternDecided(new PathCorrection(Pattern(proposed), Pattern(corrected)),
                new PathDecisionStamp(new Decider(corrector), At(correctedDate, correctedTime))), TestContext.Current.CancellationToken);
        }
    }

    [Given(Prefix + "l'audit du " + Date + " à " + Time + " du fichier (\\S+) d'([a-z-]+) ([0-9.]+), avec les constats des règles de Foundry$")]
    public async Task TheSameAudit(string teamSpace, string fileMode, string sqliteMode, string date, string time, string file, string api, string version)
    {
        var outline = new YamlContractOutlines().Outline(AuditedDocument);
        var audited = new ContractAudited(
            new ContractAudit(new AuditedContract(ApiIdentity.Of(api, version), new ContractOrigin(SourceKind.File, file)), Ruleset.Foundry().Audit(outline)),
            At(date, time));
        Assert.NotEmpty(audited.Audit.Report.Findings.Values);
        foreach (var stores in BothModes(teamSpace, fileMode, sqliteMode))
        {
            await stores.Audits.ReplaceAsync(team, SourceKind.File, null, [audited], TestContext.Current.CancellationToken);
        }
    }

    [When(@"^on lit (les changements de contrat|les exemples livrés|les décisions de chemins|les audits) de ([a-z-]+) en mode « (file) » puis en mode « (sqlite) »$")]
    public async Task TheStoresAreReadInBothModes(string state, string teamSpace, string fileMode, string sqliteMode)
    {
        var sqlite = settings;
        settings = SettingsOf(fileMode, database: null);
        var fileReading = await ReadingOf(state, StartStores(), new TeamSpaceId(teamSpace));
        settings = sqlite;
        Assert.Equal(sqliteMode, settings[StateStorageSetting]);
        readings = [fileReading, await ReadingOf(state, StartStores(), new TeamSpaceId(teamSpace))];
        nothing = await ReadingOf(state, StartStores(), Untouched);
    }

    /// <summary>The stores of a start in the file mode, then of a start in the sqlite mode on a new database.</summary>
    private IEnumerable<Stores> BothModes(string teamSpace, string fileMode, string sqliteMode)
    {
        team = new TeamSpaceId(teamSpace);
        foreach (var mode in new[] { fileMode, sqliteMode })
        {
            settings = SettingsOf(mode, mode == "sqlite" ? NewDatabase(applied: true) : null);
            yield return StartStores();
        }
    }

    /// <summary>One start of Foundry: the stores of its settings, as StoresModule registers them.</summary>
    private Stores StartStores()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        var provider = new ServiceCollection().AddSingleton<TimeProvider>(clock).AddStoresModule(configuration).BuildServiceProvider();
        return new Stores(provider.GetRequiredService<IContractChangeJournalGateway>(), provider.GetRequiredService<IDeliveredExamplesJournalGateway>(),
            provider.GetRequiredService<IMicrocksReadingStoreGateway>(), provider.GetRequiredService<IPathDecisionJournalGateway>(),
            provider.GetRequiredService<IContractAuditsGateway>());
    }

    /// <summary>What the team space reads of that state, through its list use case.</summary>
    private async Task<string> ReadingOf(string state, Stores stores, TeamSpaceId teamSpace) => state switch
    {
        "les changements de contrat" => Json(await new ListContractChangesUseCase(stores.ContractChanges, Contributor.OfTheTeam).HandleAsync(new ListContractChangesQuery(teamSpace), TestContext.Current.CancellationToken)),
        "les exemples livrés" => Json(await new ListDeliveredExamplesUseCase(stores.DeliveredExamples, stores.MicrocksReadings, TimeSpan.FromHours(1), clock, Contributor.OfTheTeam)
            .HandleAsync(new ListDeliveredExamplesQuery(teamSpace), TestContext.Current.CancellationToken)),
        "les décisions de chemins" => PathDecisionsReading(await PathPatternsOver(stores.PathDecisions).ListAsync(teamSpace, TestContext.Current.CancellationToken)),
        _ => await AuditsReading(stores.Audits, teamSpace),
    };

    private static ListPathPatternsUseCase PathPatternsOver(IPathDecisionJournalGateway journal)
    {
        var contracts = new InMemoryContracts();
        var traffic = new InMemoryObservedTraffic();
        var ownership = new OwnedApis(contracts, new TeamRepositoryOwners(new TeamSpaceRepositoryOwners(contracts)), new InMemoryContractReader());
        var teamContracts = new TeamContractSourcesReader(ownership, contracts,
            new TeamDeclaredContractFiles(new TeamSpaceContracts(contracts)), contracts, contracts, contracts);
        var observedExchanges = new ObservedTrafficExchanges(new TrafficObservations(traffic, traffic, traffic));
        return new ListPathPatternsUseCase(new PathPatternSourceReader(teamContracts, new InMemoryContractReader(), observedExchanges,
            new TeamDictionaryFiles(new TeamSpaceSettings(new NoDictionaries(), ITeamAiChoicesGateway.None()))), journal, Contributor.OfTheTeam);
    }

    /// <summary>The path patterns listed, then each decision of the journal: what was decided, on which patterns, by whom and when.</summary>
    private static string PathDecisionsReading(PathPatternListViewModel listed) =>
        Json(listed) + '\n' + string.Join('\n', listed.Decisions.Select(decided => decided.Decision switch
        {
            PathConfirmation confirmation => "confirmed " + confirmation.Pattern.Text(),
            PathCorrection correction => "corrected " + correction.Proposed.Text() + " into " + correction.Corrected.Text(),
            _ => "unknown " + decided.Decision,
        } + " by " + decided.Stamp.Decider.Name + " at " + decided.Stamp.DecidedAt.ToString("O", CultureInfo.InvariantCulture)));

    /// <summary>The audits listed, then each one retrieved whole, with its findings.</summary>
    private static async Task<string> AuditsReading(IContractAuditsGateway audits, TeamSpaceId teamSpace)
    {
        var sources = new InMemorySources();
        var ownership = new OwnedApis(sources, new TeamRepositoryOwners(new TeamSpaceRepositoryOwners(sources)), new InMemoryContractReader());
        var owned = new OwnedAuditSourceReader(audits, new OwnedApisOfDesign(ownership),
            new TeamDeclaredRepositories(new TeamSpaceContracts(sources)), new TeamPrimarySources(new TeamSpacePrimarySources(new GitIsPrimary())));
        var listed = await new ListContractAuditsUseCase(owned, Contributor.OfTheTeam).ListAsync(teamSpace, TestContext.Current.CancellationToken);
        var retrieve = new RetrieveContractAuditUseCase(owned, Contributor.OfTheTeam);
        return Json(listed) + '\n' + string.Join('\n', await Task.WhenAll(listed.Contracts.Select(async contract => Json(await retrieve.RetrieveAsync(teamSpace, contract.Key, TestContext.Current.CancellationToken)))));
    }

    private static ContractChangeDelivered Change(ContractChange change, string file, string number, string author, DateTimeOffset at) =>
        new(new ChangedContract(change, new DocumentPath(file)),
            new ContractChangeDelivered.DeliveredBy(new PullRequestAddress(PullRequestOf(number)), new DecisionStamp(new Reviewer(author), at)));

    private static ExamplePullRequestOpened Opened(ExampleSubject subject, string reviewer, string number, DateTimeOffset at) => new(
        new DeliveredExample(subject, new ExampleReview(new ExampleProduction("traffic", new ValueOrigins(new[] { OriginKind.Traffic }.ToValueList())), new Reviewer(reviewer))),
        new PullRequestOpening(
            new PullRequestLocation(new PullRequestBranches(RepositoryBranch.Of(Forge.GitHub, Repository, "main"), new BranchName("foundry/examples")),
                new Uri(PullRequestOf(number)), new PullRequestPin(number, new MergeCommit("4f2a9c1"))),
            at));

    private static string PullRequestOf(string number) => "https://github.com/" + Repository + "/pull/" + number;

    private static PathPattern Pattern(string text) => PathPattern.Parse(text, NamingOrigin.Person());

    private static string Json<T>(T value) => JsonSerializer.Serialize(value);

    private sealed record Stores(
        IContractChangeJournalGateway ContractChanges,
        IDeliveredExamplesJournalGateway DeliveredExamples,
        IMicrocksReadingStoreGateway MicrocksReadings,
        IPathDecisionJournalGateway PathDecisions,
        IContractAuditsGateway Audits);

    /// <summary>Every team holds its repository as the primary source.</summary>
    private sealed class GitIsPrimary : ITeamContractSourcesGateway
    {
        public ValueTask<global::Foundry.Domain.SharedKernel.PrimarySource> PrimarySourceAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(PrimarySource(teamSpaceId));

        public PrimarySource PrimarySource(TeamSpaceId teamSpaceId) => Domain.SharedKernel.PrimarySource.Git;
    }
}
