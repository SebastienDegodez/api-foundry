using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Application.ContractAudits;
using Foundry.Infrastructure.ContractAudits;
using Foundry.Infrastructure.Design;
using Foundry.Infrastructure.Microcks;
using Foundry.Infrastructure.Proposal;
using Foundry.Toolkit.Settings;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Foundry.Infrastructure.Stores;

/// <summary>
/// The stores kept beside the decision journal, in the folder of <c>foundry.decisions.directory</c> (<c>decisions</c> by
/// default; <c>FOUNDRY_DECISIONS_DIRECTORY</c> in the environment), one folder per team space: the contract changes
/// journal (<c>contract-changes.jsonl</c>), the delivered examples journal (<c>delivered-examples.jsonl</c>), the
/// pull requests it opened (<c>opened-pull-requests</c>) and the last
/// reading of Microcks for its examples (<c>microcks-reading.json</c>), the path
/// decisions journal (<c>path-decisions.jsonl</c>) and the last audits (<c>audits.json</c>). With <c>foundry.storage.mode</c>
/// <c>sqlite</c>, the same stores in the SQLite database of the instance instead, and with <c>postgresql</c> in the PostgreSQL
/// database every replica shares (<see cref="StateStorageModule"/>), whatever the order in which the compositions call this.
/// Building them touches no file.
/// </summary>
public static class StoresModule
{
    /// <summary>The setting naming the folder of the stores.</summary>
    public const string DecisionsDirectory = "foundry.decisions.directory";

    public static IServiceCollection AddStoresModule(this IServiceCollection services, IConfiguration configuration)
    {
        AddMicrocksLastReading(services, configuration);
        if (services.TryAddStateDatabase(configuration))
        {
            // foundry.storage.mode sqlite: the same stores in the database of the instance (PRD of the portal §12).
            services.TryAddSingleton<IContractChangeJournalGateway>(provider => new SqliteContractChangeJournal(provider.GetRequiredService<SqliteStateDatabase>()));
            services.TryAddSingleton<IDeliveredExamplesJournalGateway>(provider => new SqliteDeliveredExamplesJournal(provider.GetRequiredService<SqliteStateDatabase>()));
            services.TryAddSingleton<IOpenedPullRequestsGateway>(provider => new DatabaseOpenedPullRequests(provider.GetRequiredService<SqliteStateDatabase>()));
            services.TryAddSingleton<IMicrocksReadingStoreGateway>(provider => new SqliteMicrocksReadings(provider.GetRequiredService<SqliteStateDatabase>()));
            services.TryAddSingleton<IPathDecisionJournalGateway>(provider => new SqlitePathDecisionJournal(provider.GetRequiredService<SqliteStateDatabase>()));
            services.TryAddSingleton<IContractAuditsGateway>(provider => new SqliteContractAudits(provider.GetRequiredService<SqliteStateDatabase>()));
            return services;
        }

        if (services.TryAddPostgresStateDatabase(configuration))
        {
            // foundry.storage.mode postgresql: the same stores in the database every replica shares (PRD of the portal §12).
            services.TryAddSingleton<IContractChangeJournalGateway>(provider => new PostgresContractChangeJournal(provider.GetRequiredService<PostgresStateDatabase>()));
            services.TryAddSingleton<IDeliveredExamplesJournalGateway>(provider => new PostgresDeliveredExamplesJournal(provider.GetRequiredService<PostgresStateDatabase>()));
            services.TryAddSingleton<IOpenedPullRequestsGateway>(provider => new DatabaseOpenedPullRequests(provider.GetRequiredService<PostgresStateDatabase>()));
            services.TryAddSingleton<IMicrocksReadingStoreGateway>(provider => new PostgresMicrocksReadings(provider.GetRequiredService<PostgresStateDatabase>()));
            services.TryAddSingleton<IPathDecisionJournalGateway>(provider => new PostgresPathDecisionJournal(provider.GetRequiredService<PostgresStateDatabase>()));
            services.TryAddSingleton<IContractAuditsGateway>(provider => new PostgresContractAudits(provider.GetRequiredService<PostgresStateDatabase>()));
            return services;
        }

        services.TryAddSingleton<IContractChangeJournalGateway>(_ => new FileContractChangeJournal(DecisionsDirectoryOf(configuration)));
        services.TryAddSingleton<IDeliveredExamplesJournalGateway>(_ => new FileDeliveredExamplesJournal(DecisionsDirectoryOf(configuration)));
        services.TryAddSingleton<IOpenedPullRequestsGateway>(_ => new FileOpenedPullRequests(DecisionsDirectoryOf(configuration)));
        services.TryAddSingleton<IMicrocksReadingStoreGateway>(_ => new FileMicrocksReadings(DecisionsDirectoryOf(configuration)));
        services.TryAddSingleton<IPathDecisionJournalGateway>(_ => new FilePathDecisionJournal(DecisionsDirectoryOf(configuration)));
        services.TryAddSingleton<IContractAuditsGateway>(_ => new FileContractAudits(DecisionsDirectoryOf(configuration)));
        return services;
    }

    /// <summary>What Foundry read last in Microcks, for the traffic counts while it does not answer, where the state is kept.</summary>
    private static void AddMicrocksLastReading(IServiceCollection services, IConfiguration configuration)
    {
        if (services.TryAddDatabaseOfState(configuration))
        {
            services.TryAddSingleton<IMicrocksDocuments>(provider => new DatabaseMicrocksDocuments(provider.GetRequiredService<IStateDatabase>()));
        }

        services.TryAddSingleton<IMicrocksDocuments>(_ => new FileMicrocksDocuments(DecisionsDirectoryOf(configuration)));
        services.TryAddSingleton<IMicrocksLastReadingGateway>(provider => new MicrocksLastReading(provider.GetRequiredService<IMicrocksDocuments>()));
    }

    /// <summary>The folder of <c>foundry.decisions.directory</c>, <c>decisions</c> when unset.</summary>
    public static string DecisionsDirectoryOf(IConfiguration configuration) =>
        FoundrySettings.Text(configuration, DecisionsDirectory) is { Length: > 0 } directory ? directory : "decisions";
}
