using Foundry.Application.Catalogue;
using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Application.Shared.Proposal;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.Design;
using Foundry.Infrastructure.Proposal;
using Foundry.Infrastructure.Settings;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Foundry.Infrastructure.Stores;

/// <summary>
/// Where an instance keeps the state Foundry produces (PRD of the portal §12), chosen at start by
/// <c>foundry.storage.mode</c> (<c>FOUNDRY_STORAGE_MODE</c>, the chart's <c>storage.mode</c>): <c>file</c>, the default, in
/// the folder of <c>foundry.decisions.directory</c>; <c>sqlite</c>, in the SQLite database of
/// <c>foundry.storage.sqlite.path</c> (<c>FOUNDRY_STORAGE_SQLITE_PATH</c>), whose schema the chart's schema Job applies
/// before the start. The same repositories and gateways either way: the proposals, the contracts proposed from the
/// traffic and the decision journal; the catalogue, the traffic counts and the divergence decisions, with the lock that
/// lets one pass of the projection run at a time.
/// </summary>
public static class StateStorage
{
    /// <summary>The setting naming the storage mode.</summary>
    public const string Mode = "foundry.storage.mode";

    /// <summary>The setting naming the SQLite database file.</summary>
    public const string SqlitePath = "foundry.storage.sqlite.path";

    public static IServiceCollection AddFoundryStateStorage(this IServiceCollection services, IConfiguration configuration)
    {
        var mode = FoundrySettings.Text(configuration, Mode) is { Length: > 0 } chosen ? chosen : "file";
        if (mode is not ("file" or "sqlite"))
        {
            // Stryker disable once String : exception message; the test reads the setting it names
            throw new InvalidOperationException($"{Mode} is {mode}: Foundry keeps its state in file (the default) or sqlite");
        }

        if (mode == "sqlite")
        {
            // Stryker disable once String : exception message; the test reads the setting it names
            var path = FoundrySettings.Text(configuration, SqlitePath) is { Length: > 0 } file ? file : throw new InvalidOperationException($"{SqlitePath} is required when {Mode} is sqlite: the file of the database the chart's schema Job prepared");
            // Built at start (HttpApi): a database at another version of the schema stops the start.
            services.TryAddSingleton(_ => new SqliteStateDatabase(path));
            services.TryAddSingleton(provider => new SqliteProposalStore(provider.GetRequiredService<SqliteStateDatabase>(),
                provider.GetService<TimeProvider>() ?? TimeProvider.System));
            services.TryAddSingleton<IProposalRepository>(provider => provider.GetRequiredService<SqliteProposalStore>());
            services.TryAddSingleton<IKeptProposalsGateway>(provider => provider.GetRequiredService<SqliteProposalStore>());
            services.TryAddSingleton(provider => new SqliteProposedContractStore(provider.GetRequiredService<SqliteStateDatabase>()));
            services.TryAddSingleton<IProposedContractRepository>(provider => provider.GetRequiredService<SqliteProposedContractStore>());
            services.TryAddSingleton<IProposedContractSpacesGateway>(provider => provider.GetRequiredService<SqliteProposedContractStore>());
            services.TryAddSingleton<IDecisionJournalGateway>(provider => new SqliteDecisionJournal(provider.GetRequiredService<SqliteStateDatabase>()));
            AddSqliteCatalogueAndCounts(services);
            return services;
        }

        var directory = StoreServices.DecisionsDirectoryOf(configuration);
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
        AddFileCatalogueAndCounts(services, directory);
        return services;
    }

    /// <summary>
    /// The catalogue (its internal view and the operations of each API, FR-101, FR-103), the traffic counts of each replica
    /// and their sum (FR-102, FR-103) and the divergence decisions (E2.10) in the database. One replica writes it (the chart
    /// refuses more), so one pass of the projection at a time is a lock of the process, never a file.
    /// </summary>
    private static void AddSqliteCatalogueAndCounts(IServiceCollection services)
    {
        services.TryAddSingleton<ICatalogueStoreGateway>(provider => new SqliteCatalogueStore(provider.GetRequiredService<SqliteStateDatabase>()));
        services.TryAddSingleton<IApiOperationsStoreGateway>(provider => new SqliteApiOperationsStore(provider.GetRequiredService<SqliteStateDatabase>()));
        services.TryAddSingleton(_ => new CatalogueProjectionLock(Path.Combine(Path.GetTempPath(), "foundry-skeleton")));
        services.TryAddSingleton<IReplicaTrafficCountsRepository>(provider => new SqliteReplicaTrafficCounts(provider.GetRequiredService<SqliteStateDatabase>()));
        services.TryAddSingleton<ISummedTrafficCountsGateway>(provider => new SqliteSummedTrafficCounts(provider.GetRequiredService<SqliteStateDatabase>()));
        services.TryAddSingleton<IDivergenceDecisionJournalGateway>(provider => new SqliteDivergenceDecisionJournal(provider.GetRequiredService<SqliteStateDatabase>()));
    }

    /// <summary>
    /// The catalogue, the traffic counts and the divergence decisions in the folder the replicas share: the internal view and
    /// the operations under <c>.catalogue/</c>, with the lock that lets one replica project at a time; the counts of each
    /// replica, their sum and the divergence decisions in the folder of each team space.
    /// </summary>
    private static void AddFileCatalogueAndCounts(IServiceCollection services, string directory)
    {
        services.TryAddSingleton<ICatalogueStoreGateway>(_ => new FileCatalogueStore(directory));
        services.TryAddSingleton<IApiOperationsStoreGateway>(_ => new FileApiOperationsStore(directory));
        services.TryAddSingleton(_ => new CatalogueProjectionLock(directory));
        services.TryAddSingleton<IReplicaTrafficCountsRepository>(_ => new FileReplicaTrafficCounts(directory));
        services.TryAddSingleton<ISummedTrafficCountsGateway>(_ => new FileSummedTrafficCounts(directory));
        services.TryAddSingleton<IDivergenceDecisionJournalGateway>(_ => new FileDivergenceDecisionJournal(directory,
            reason => Console.Error.WriteLine("divergence decision skipped: " + reason)));
    }
}
