using Foundry.Application.Proposal;
using Foundry.Application.Shared.Proposal;
using Foundry.Domain.Proposal;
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
/// before the start. The same repositories and gateways either way: here the proposals, the contracts proposed from the
/// traffic and the decision journal; the stores beside them in <see cref="StoreServices"/>.
/// </summary>
public static class StateStorage
{
    /// <summary>The setting naming the storage mode.</summary>
    public const string Mode = "foundry.storage.mode";

    /// <summary>The setting naming the SQLite database file.</summary>
    public const string SqlitePath = "foundry.storage.sqlite.path";

    public static IServiceCollection AddFoundryStateStorage(this IServiceCollection services, IConfiguration configuration)
    {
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
        return services;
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
        var mode = FoundrySettings.Text(configuration, Mode) is { Length: > 0 } chosen ? chosen : "file";
        if (mode is not ("file" or "sqlite"))
        {
            // Stryker disable once String : exception message; the test reads the setting it names
            throw new InvalidOperationException($"{Mode} is {mode}: Foundry keeps its state in file (the default) or sqlite");
        }

        if (mode == "file")
        {
            return false;
        }

        // Stryker disable once String : exception message; the test reads the setting it names
        var path = FoundrySettings.Text(configuration, SqlitePath) is { Length: > 0 } file ? file : throw new InvalidOperationException($"{SqlitePath} is required when {Mode} is sqlite: the file of the database the chart's schema Job prepared");
        services.TryAddSingleton(_ => new SqliteStateDatabase(path));
        return true;
    }
}
