using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Application.Shared.ContractAudits;
using Foundry.Infrastructure.ContractAudits;
using Foundry.Infrastructure.Design;
using Foundry.Infrastructure.Proposal;
using Foundry.Infrastructure.Settings;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Foundry.Infrastructure.Stores;

/// <summary>
/// The stores kept beside the decision journal, in the folder of <c>foundry.decisions.directory</c> (<c>decisions</c> by
/// default; <c>FOUNDRY_DECISIONS_DIRECTORY</c> in the environment), one folder per team space: the contract changes
/// journal (<c>contract-changes.jsonl</c>), the delivered examples journal (<c>delivered-examples.jsonl</c>) and the last
/// reading of Microcks for its examples (<c>microcks-reading.json</c>), the path
/// decisions journal (<c>path-decisions.jsonl</c>) and the last audits (<c>audits.json</c>). With <c>foundry.storage.mode</c>
/// <c>sqlite</c>, the same stores in the SQLite database of the instance instead (<see cref="StateStorage"/>), whatever the
/// order in which the compositions call this. Building them touches no file.
/// </summary>
public static class StoreServices
{
    /// <summary>The setting naming the folder of the stores.</summary>
    public const string DecisionsDirectory = "foundry.decisions.directory";

    public static IServiceCollection AddFoundryStores(this IServiceCollection services, IConfiguration configuration)
    {
        if (StateStorage.KeepsStateInSqlite(services, configuration))
        {
            // foundry.storage.mode sqlite: the same stores in the database of the instance (PRD of the portal §12).
            services.TryAddSingleton<IContractChangeJournalGateway>(provider => new SqliteContractChangeJournal(provider.GetRequiredService<SqliteStateDatabase>()));
            services.TryAddSingleton<IDeliveredExamplesJournalGateway>(provider => new SqliteDeliveredExamplesJournal(provider.GetRequiredService<SqliteStateDatabase>()));
            services.TryAddSingleton<IMicrocksReadingStoreGateway>(provider => new SqliteMicrocksReadings(provider.GetRequiredService<SqliteStateDatabase>()));
            services.TryAddSingleton<IPathDecisionJournalGateway>(provider => new SqlitePathDecisionJournal(provider.GetRequiredService<SqliteStateDatabase>()));
            services.TryAddSingleton<IContractAuditsGateway>(provider => new SqliteContractAudits(provider.GetRequiredService<SqliteStateDatabase>()));
            return services;
        }

        services.TryAddSingleton<IContractChangeJournalGateway>(_ => new FileContractChangeJournal(DecisionsDirectoryOf(configuration)));
        services.TryAddSingleton<IDeliveredExamplesJournalGateway>(_ => new FileDeliveredExamplesJournal(DecisionsDirectoryOf(configuration)));
        services.TryAddSingleton<IMicrocksReadingStoreGateway>(_ => new FileMicrocksReadings(DecisionsDirectoryOf(configuration)));
        services.TryAddSingleton<IPathDecisionJournalGateway>(_ => new FilePathDecisionJournal(DecisionsDirectoryOf(configuration)));
        services.TryAddSingleton<IContractAuditsGateway>(_ => new FileContractAudits(DecisionsDirectoryOf(configuration)));
        return services;
    }

    /// <summary>The folder of <c>foundry.decisions.directory</c>, <c>decisions</c> when unset.</summary>
    public static string DecisionsDirectoryOf(IConfiguration configuration) =>
        FoundrySettings.Text(configuration, DecisionsDirectory) is { Length: > 0 } directory ? directory : "decisions";
}
