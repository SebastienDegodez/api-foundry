using Foundry.Application.Catalogue;
using Foundry.Application.Catalogue.Published;
using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Application.Shared;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.ContractScores;
using Foundry.Infrastructure.Design;
using Foundry.Infrastructure.Proposal;
using Foundry.Toolkit.Settings;
using Foundry.Infrastructure.TeamContext;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Foundry.Infrastructure.Stores;

/// <summary>
/// Where an instance keeps the state Foundry produces (PRD of the portal §12), chosen at start by
/// <c>foundry.storage.mode</c> (<c>FOUNDRY_STORAGE_MODE</c>, the chart's <c>storage.mode</c>): <c>file</c>, the default, in
/// the folder of <c>foundry.decisions.directory</c>; <c>sqlite</c>, in the SQLite database of
/// <c>foundry.storage.sqlite.path</c> (<c>FOUNDRY_STORAGE_SQLITE_PATH</c>), whose schema the chart's schema Job applies
/// before the start; <c>postgresql</c>, in the PostgreSQL database every replica shares, reached through the file of
/// <c>foundry.storage.postgresql.connection-path</c> (<c>FOUNDRY_STORAGE_POSTGRESQL_CONNECTION_PATH</c>), the connection
/// Secret the chart mounts, the states not kept there yet staying in the files. The same repositories and gateways
/// either way: here the proposals, their automatic merges, the contracts proposed from the traffic and the decision journal, the catalogue, the
/// traffic counts and the divergence decisions, with the lock that lets one pass of the projection run at a time; the
/// stores beside them in <see cref="StoresModule"/>, the team memory and the first-launch journal in
/// <c>TeamSpaceModule</c>, the AI calls and outputs in <c>AiModule</c>.
/// </summary>
public static class StateStorageModule
{
    /// <summary>The setting naming the storage mode.</summary>
    public const string Mode = "foundry.storage.mode";

    /// <summary>The setting naming the SQLite database file.</summary>
    public const string SqlitePath = "foundry.storage.sqlite.path";

    /// <summary>The setting naming the file of the PostgreSQL connection string, mounted from the connection Secret.</summary>
    public const string PostgresqlConnectionPath = "foundry.storage.postgresql.connection-path";

    public static IServiceCollection AddStateStorageModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddTeamBindings(configuration);
        // One reading of who owns what now, behind the catalogue and behind what the partners and the people who did not sign in are shown (A4.2).
        services.TryAddSingleton<ICatalogueStoreGateway>(provider => provider.GetRequiredService<CatalogueOwnedNow>());
        services.AddApiDeletions(configuration);
        services.TryAddSingleton<IApisShownOutsideGateway>(provider => new ShownOutsideWithoutDeleted(provider.GetRequiredService<CatalogueOwnedNow>(), provider.GetRequiredService<IDeletedApis>()));
        // A4.2: the APIs no team owns, for the contexts that keep something of an API or change one (audits, proposals, SDK).
        services.TryAddSingleton<IUnownedApis>(provider => new UnownedApis(provider.GetRequiredService<ICatalogueStoreGateway>()));
        if (services.TryAddStateDatabase(configuration))
        {
            services.TryAddSingleton(provider => new SqliteProposalStore(provider.GetRequiredService<SqliteStateDatabase>(),
                provider.GetService<TimeProvider>() ?? TimeProvider.System));
            services.TryAddSingleton<IProposalRepository>(provider => provider.GetRequiredService<SqliteProposalStore>());
            services.TryAddSingleton<IKeptProposalsGateway>(provider => provider.GetRequiredService<SqliteProposalStore>());
            services.TryAddSingleton(provider => new SqliteProposedContractStore(provider.GetRequiredService<SqliteStateDatabase>()));
            services.TryAddSingleton<IProposedContractRepository>(provider => provider.GetRequiredService<SqliteProposedContractStore>());
            services.TryAddSingleton<IProposedContractSpacesGateway>(provider => provider.GetRequiredService<SqliteProposedContractStore>());
            services.TryAddSingleton<IDecisionJournalGateway>(provider => new SqliteDecisionJournal(provider.GetRequiredService<SqliteStateDatabase>()));
            services.TryAddSingleton<IAutomaticMergeRepository>(provider => new DatabaseAutomaticMerges(provider.GetRequiredService<SqliteStateDatabase>()));
            services.TryAddSingleton<IContractEvolutionRepository>(provider => new DatabaseContractEvolutions(provider.GetRequiredService<SqliteStateDatabase>()));
            AddSqliteCatalogueAndTraffic(services);
            return services;
        }

        var directory = StoresModule.DecisionsDirectoryOf(configuration);
        if (services.TryAddPostgresStateDatabase(configuration))
        {
            services.TryAddSingleton(provider => new PostgresProposalStore(provider.GetRequiredService<PostgresStateDatabase>(),
                provider.GetService<TimeProvider>() ?? TimeProvider.System));
            services.TryAddSingleton<IProposalRepository>(provider => provider.GetRequiredService<PostgresProposalStore>());
            services.TryAddSingleton<IKeptProposalsGateway>(provider => provider.GetRequiredService<PostgresProposalStore>());
            services.TryAddSingleton(provider => new PostgresProposedContractStore(provider.GetRequiredService<PostgresStateDatabase>()));
            services.TryAddSingleton<IProposedContractRepository>(provider => provider.GetRequiredService<PostgresProposedContractStore>());
            services.TryAddSingleton<IProposedContractSpacesGateway>(provider => provider.GetRequiredService<PostgresProposedContractStore>());
            services.TryAddSingleton<IDecisionJournalGateway>(provider => new PostgresDecisionJournal(provider.GetRequiredService<PostgresStateDatabase>()));
            services.TryAddSingleton<IAutomaticMergeRepository>(provider => new DatabaseAutomaticMerges(provider.GetRequiredService<PostgresStateDatabase>()));
            services.TryAddSingleton<IContractEvolutionRepository>(provider => new DatabaseContractEvolutions(provider.GetRequiredService<PostgresStateDatabase>()));
            services.TryAddSingleton<ProposalLocks>(provider => new PostgresProposalLocks(provider.GetRequiredService<PostgresStateDatabase>()));
            AddPostgresCatalogueAndTraffic(services, configuration);
            return services;
        }

        // One JSON document per proposal under foundry.decisions.directory, shared by the replicas.
        services.TryAddSingleton(provider => new FileProposalStore(directory,
            provider.GetService<TimeProvider>() ?? TimeProvider.System, reason => Console.Error.WriteLine("proposal skipped: " + reason)));
        services.TryAddSingleton<IProposalRepository>(provider => provider.GetRequiredService<FileProposalStore>());
        services.TryAddSingleton<IKeptProposalsGateway>(provider => provider.GetRequiredService<FileProposalStore>());
        // The contracts proposed from traffic (FR-107): one JSON document each in the same folder, never purged.
        services.TryAddSingleton(_ => new FileProposedContractStore(directory, reason => Console.Error.WriteLine("proposed contract skipped: " + reason)));
        services.TryAddSingleton<IProposedContractRepository>(provider => provider.GetRequiredService<FileProposedContractStore>());
        // EP-001-S15: every team space keeping proposed contracts, for the published query the catalogue asks.
        services.TryAddSingleton<IProposedContractSpacesGateway>(provider => provider.GetRequiredService<FileProposedContractStore>());
        // One decisions.jsonl per team space in the same folder, appended.
        services.TryAddSingleton<IDecisionJournalGateway>(_ => new FileDecisionJournal(directory, reason => Console.Error.WriteLine("decision skipped: " + reason)));
        // The automatic merges (E4.3), one JSON document each beside the proposals, and the lock of a proposal between replicas.
        services.TryAddSingleton<IAutomaticMergeRepository>(_ => new FileAutomaticMerges(directory));
        // The evolutions of contracts the agents propose (FR-204), one JSON document each, never purged.
        services.TryAddSingleton<IContractEvolutionRepository>(_ => new FileContractEvolutions(directory));
        services.TryAddSingleton<ProposalLocks>(_ => new FileProposalLocks(directory));
        AddFileCatalogueAndTraffic(services, directory);
        return services;
    }

    /// <summary>The journal of the deletions of the APIs (A2.9), where the state is kept, and the one rule « is this API deleted » every reading of an API asks.</summary>
    internal static void AddApiDeletions(this IServiceCollection services, IConfiguration configuration)
    {
        if (services.TryAddDatabaseOfState(configuration))
        {
            services.TryAddSingleton<IApiDeletionLines>(provider => new DatabaseApiDeletionLines(provider.GetRequiredService<IStateDatabase>()));
        }

        services.TryAddSingleton<IApiDeletionLines>(_ => new FileApiDeletionLines(StoresModule.DecisionsDirectoryOf(configuration)));
        services.TryAddSingleton(provider => new ApiDeletionJournal(provider.GetRequiredService<IApiDeletionLines>()));
        services.TryAddSingleton<IApiDeletionJournalGateway>(provider => provider.GetRequiredService<ApiDeletionJournal>());
        services.TryAddSingleton<IKeptApiDeletionsGateway>(provider => provider.GetRequiredService<ApiDeletionJournal>());
        services.TryAddSingleton<IDeletedApis>(provider => provider.GetRequiredService<ApiDeletionJournal>());
    }

    /// <summary>The catalogue of this store, its APIs owned by the space they are assigned to, else by the teams their repositories belong to, when it is read (A2.8, A4.1).</summary>
    private static CatalogueOwnedNow OwnedNow(ICatalogueStoreGateway store, IServiceProvider provider) => new(store, provider.GetRequiredService<ITeamSpaceRepositoryOwners>());

    /// <summary>
    /// The catalogue (its internal view and the operations of each API, FR-101, FR-103), the traffic counts of each replica
    /// and their sum (FR-102, FR-103) and the divergence decisions (E2.10) in the database. One replica writes it (the chart
    /// refuses more), so one pass of the projection at a time is a lock of the process, never a file.
    /// </summary>
    private static void AddSqliteCatalogueAndTraffic(IServiceCollection services)
    {
        services.TryAddSingleton(provider => OwnedNow(new SqliteCatalogueStore(provider.GetRequiredService<SqliteStateDatabase>()), provider));
        services.TryAddSingleton<IApiOperationsStoreGateway>(provider => new SqliteApiOperationsStore(provider.GetRequiredService<SqliteStateDatabase>()));
        services.TryAddSingleton<ICatalogueProjectionLock>(_ => CatalogueProjectionLock.OneReplica());
        services.TryAddSingleton(_ => new PartnerMockPasses(CatalogueProjectionLock.OneReplica(), ICatalogueProjectionSlots.EveryPassRuns));
        services.TryAddSingleton(_ => new ScoringPasses(CatalogueProjectionLock.OneReplica()));
        services.TryAddSingleton<IReplicaTrafficCountsRepository>(provider => new SqliteReplicaTrafficCounts(provider.GetRequiredService<SqliteStateDatabase>()));
        services.TryAddSingleton<ISummedTrafficCountsGateway>(provider => new SqliteSummedTrafficCounts(provider.GetRequiredService<SqliteStateDatabase>()));
        services.TryAddSingleton<IDivergenceDecisionJournalGateway>(provider => new SqliteDivergenceDecisionJournal(provider.GetRequiredService<SqliteStateDatabase>()));
        services.TryAddSingleton(provider => new TrafficRecords(
            skipped => new SqliteReplicaTrafficCounts(provider.GetRequiredService<SqliteStateDatabase>(), skipped),
            skipped => new SqliteDivergenceDecisionJournal(provider.GetRequiredService<SqliteStateDatabase>(), skipped)));
    }

    /// <summary>
    /// The catalogue, the traffic counts and the divergence decisions in the database every replica shares, with the lock of
    /// the database that lets one replica project at a time, and the slots that let the replicas project once per interval
    /// of <c>foundry.catalogue.projection-interval</c> between them (#618 AC-02, Q1).
    /// </summary>
    private static void AddPostgresCatalogueAndTraffic(IServiceCollection services, IConfiguration configuration)
    {
        services.TryAddSingleton(provider => new PostgresCatalogueStore(provider.GetRequiredService<PostgresStateDatabase>()));
        services.TryAddSingleton(provider => OwnedNow(provider.GetRequiredService<PostgresCatalogueStore>(), provider));
        services.TryAddSingleton<IApiOperationsStoreGateway>(provider => new PostgresApiOperationsStore(provider.GetRequiredService<PostgresStateDatabase>()));
        services.TryAddSingleton<ICatalogueProjectionLock>(provider => new PostgresCatalogueProjectionLock(provider.GetRequiredService<PostgresStateDatabase>()));
        services.TryAddSingleton<ICatalogueProjectionSlots>(provider => new PostgresCatalogueProjectionSlots(provider.GetRequiredService<PostgresStateDatabase>(),
            CatalogueModule.ProjectionIntervalOf(configuration)));
        services.TryAddSingleton(provider => PostgresPartnerMockPassesOf(provider.GetRequiredService<PostgresStateDatabase>(), configuration));
        services.TryAddSingleton(provider => new ScoringPasses(new PostgresCatalogueProjectionLock(provider.GetRequiredService<PostgresStateDatabase>(), PostgresLockKinds.Scorings)));
        services.TryAddSingleton<IReplicaTrafficCountsRepository>(provider => new PostgresReplicaTrafficCounts(provider.GetRequiredService<PostgresStateDatabase>()));
        services.TryAddSingleton<ISummedTrafficCountsGateway>(provider => new PostgresSummedTrafficCounts(provider.GetRequiredService<PostgresStateDatabase>()));
        services.TryAddSingleton<IDivergenceDecisionJournalGateway>(provider => new PostgresDivergenceDecisionJournal(provider.GetRequiredService<PostgresStateDatabase>()));
        services.TryAddSingleton(provider => new TrafficRecords(
            skipped => new PostgresReplicaTrafficCounts(provider.GetRequiredService<PostgresStateDatabase>(), skipped),
            skipped => new PostgresDivergenceDecisionJournal(provider.GetRequiredService<PostgresStateDatabase>(), skipped)));
    }

    private static PartnerMockPasses PostgresPartnerMockPassesOf(PostgresStateDatabase database, IConfiguration configuration) => new(
        new PostgresCatalogueProjectionLock(database, PostgresLockKinds.PartnerMocks),
        new PostgresCatalogueProjectionSlots(database, CatalogueModule.PartnerProjectionIntervalOf(configuration), PartnerMockPasses.Slot));

    /// <summary>
    /// The catalogue, the traffic counts and the divergence decisions in the folder the replicas share: the internal view and
    /// the operations under <c>.catalogue/</c>, with the lock that lets one replica project at a time; the counts of each
    /// replica, their sum and the divergence decisions in the folder of each team space.
    /// </summary>
    private static void AddFileCatalogueAndTraffic(IServiceCollection services, string directory)
    {
        services.TryAddSingleton(provider => OwnedNow(new FileCatalogueStore(directory), provider));
        services.TryAddSingleton<IApiOperationsStoreGateway>(_ => new FileApiOperationsStore(directory));
        services.TryAddSingleton<ICatalogueProjectionLock>(_ => new CatalogueProjectionLock(directory));
        services.TryAddSingleton(_ => new PartnerMockPasses(new CatalogueProjectionLock(directory, PartnerMockPasses.LockFile), ICatalogueProjectionSlots.EveryPassRuns));
        services.TryAddSingleton(_ => new ScoringPasses(new CatalogueProjectionLock(directory, ScoringPasses.LockFile)));
        services.TryAddSingleton<IReplicaTrafficCountsRepository>(_ => new FileReplicaTrafficCounts(directory));
        services.TryAddSingleton<ISummedTrafficCountsGateway>(_ => new FileSummedTrafficCounts(directory));
        services.TryAddSingleton<IDivergenceDecisionJournalGateway>(_ => new FileDivergenceDecisionJournal(directory,
            reason => Console.Error.WriteLine("divergence decision skipped: " + reason)));
        services.TryAddSingleton(_ => new TrafficRecords(
            skipped => new FileReplicaTrafficCounts(directory, skipped), skipped => new FileDivergenceDecisionJournal(directory, skipped)));
    }

    /// <summary>
    /// Registers the SQLite database of <c>foundry.storage.sqlite.path</c> when the instance keeps its state in SQLite, as
    /// <c>foundry.storage.mode</c> says (<c>file</c> when unset), and tells whether it does. The database is built at start
    /// (<c>HttpApi</c>): one at another version of the schema stops the start. Every composition of the state asks it,
    /// whatever its order.
    /// </summary>
    /// <exception cref="InvalidOperationException">A mode Foundry does not know, or the sqlite mode without its path.</exception>
    internal static bool TryAddStateDatabase(this IServiceCollection services, IConfiguration configuration)
    {
        if (ModeOf(configuration) != "sqlite")
        {
            return false;
        }

        // Stryker disable once String : exception message; the test reads the setting it names
        var path = FoundrySettings.Text(configuration, SqlitePath) is { Length: > 0 } file ? file : throw new InvalidOperationException($"{SqlitePath} is required when {Mode} is sqlite: the file of the database the chart's schema Job prepared");
        services.TryAddSingleton(_ => new SqliteStateDatabase(path));
        return true;
    }

    /// <summary>
    /// Registers the PostgreSQL database whose connection string is the file of <c>foundry.storage.postgresql.connection-path</c>
    /// when the instance keeps its state in PostgreSQL, and tells whether it does. The states not kept in the database yet
    /// stay in the files of <c>foundry.decisions.directory</c>. The database is built at start (<c>HttpApi</c>): one at another
    /// version of the schema stops the start.
    /// </summary>
    /// <exception cref="InvalidOperationException">The postgresql mode without the path of the file of its connection URI.</exception>
    internal static bool TryAddPostgresStateDatabase(this IServiceCollection services, IConfiguration configuration)
    {
        if (ModeOf(configuration) != "postgresql")
        {
            return false;
        }

        // Stryker disable once String : exception message; the scenario reads the setting it names (S3)
        var path = FoundrySettings.Text(configuration, PostgresqlConnectionPath) is { Length: > 0 } file ? file : throw new InvalidOperationException($"{PostgresqlConnectionPath} is required when {Mode} is postgresql: the file of the connection URI the chart mounts from its Secret");
        services.TryAddSingleton(_ => new PostgresStateDatabase(path));
        return true;
    }

    /// <summary>
    /// Registers the database of the instance's state as the stores that read and write the same rows in both dialects see
    /// it (<see cref="IStateDatabase"/>): SQLite or PostgreSQL as <c>foundry.storage.mode</c> says; false in file mode.
    /// </summary>
    internal static bool TryAddDatabaseOfState(this IServiceCollection services, IConfiguration configuration)
    {
        if (services.TryAddStateDatabase(configuration))
        {
            services.TryAddSingleton<IStateDatabase>(provider => provider.GetRequiredService<SqliteStateDatabase>());
            return true;
        }

        if (services.TryAddPostgresStateDatabase(configuration))
        {
            services.TryAddSingleton<IStateDatabase>(provider => provider.GetRequiredService<PostgresStateDatabase>());
            return true;
        }

        return false;
    }

    /// <summary>The storage mode of <c>foundry.storage.mode</c>, <c>file</c> when unset.</summary>
    /// <exception cref="InvalidOperationException">A mode Foundry does not know.</exception>
    public static string ModeOf(IConfiguration configuration)
    {
        var mode = FoundrySettings.Text(configuration, Mode) is { Length: > 0 } chosen ? chosen : "file";
        if (mode is not ("file" or "sqlite" or "postgresql"))
        {
            // Stryker disable once String : exception message; the test reads the setting it names
            throw new InvalidOperationException($"{Mode} is {mode}: Foundry keeps its state in file (the default), sqlite or postgresql");
        }

        return mode;
    }

    /// <summary>
    /// Whether the database of the instance answers within two seconds (#618 AC-04), <c>null</c> in file mode where there is
    /// none. A database that does not answer is a state, never an error, and Foundry's own probes never ask it (NFR-003).
    /// </summary>
    public static async Task<bool?> DatabaseAnswersAsync(this IServiceProvider services, IConfiguration configuration, CancellationToken cancellation) =>
        ModeOf(configuration) switch
        {
            "postgresql" => await services.GetRequiredService<PostgresStateDatabase>().AnswersAsync(cancellation).ConfigureAwait(false),
            "sqlite" => await services.GetRequiredService<SqliteStateDatabase>().AnswersAsync(cancellation).ConfigureAwait(false),
            _ => null,
        };
}
