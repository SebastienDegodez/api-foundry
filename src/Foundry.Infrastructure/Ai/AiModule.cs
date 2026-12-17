using Foundry.Application.TeamSpace;
using Foundry.Application.TeamSpace.Published;
using Foundry.Application.Design;
using Foundry.Infrastructure.Design;
using Foundry.Infrastructure.Settings;
using Foundry.Infrastructure.Stores;
using Foundry.Infrastructure.TeamContext;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Foundry.Infrastructure.Ai;

/// <summary>
/// Composition of the AI providers (E4.5, PRD §11 Audit): the engines the instance's settings enable, each for the team spaces they name, behind the one
/// <see cref="IAiEngineGateway"/>; the journal of their calls, one file per team space, and the AI outputs, one file per provider and API version, under
/// <c>foundry.decisions.directory</c>, or in the SQLite database of the instance as <c>foundry.storage.mode</c> says; and the AI each team space chose in its <c>.foundry/config.yaml</c> (the team folder). Settings <c>foundry.ai.*</c>, and their
/// environment variables (<c>FOUNDRY_AI_OPENAI_URL</c>…). Building touches no file and starts no process.
/// </summary>
public static class AiModule
{
    private const string CopilotSpaces = "foundry.ai.copilot-cli.spaces";
    private const string OpenAiSpaces = "foundry.ai.openai.spaces";

    /// <summary>
    /// The engines the instance enables: GitHub Copilot CLI when <c>foundry.ai.copilot-cli.command</c> can be run and its
    /// <c>model</c> is configured (<c>timeout</c> 60 s, <c>concurrent-runs</c> 2, <c>spaces</c> every one by default); an
    /// OpenAI-compatible endpoint when <c>foundry.ai.openai.url</c> is configured with its <c>model</c> (<c>key-path</c>,
    /// <c>timeout</c> 30 s, <c>concurrent-calls</c> 4), serving no team space until its <c>spaces</c> are named (<c>*</c>
    /// for every one: deny by default). A setting that cannot be used stops the start, naming it.
    /// </summary>
    public static IServiceCollection AddAiModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.TryAddSingleton<IAiEngineGateway>(_ => Engines(configuration));
        services.TryAddSingleton<AiStartCheck>();
        if (services.TryAddStateDatabase(configuration))
        {
            // foundry.storage.mode sqlite: the journal and the outputs in the database of the instance (PRD of the portal §12).
            services.TryAddSingleton<IAiUsageJournalGateway>(provider =>
                new SqliteAiUsageJournal(provider.GetRequiredService<SqliteStateDatabase>(), provider.GetService<TimeProvider>() ?? TimeProvider.System));
            services.TryAddSingleton<IAiOutputsGateway>(provider => new SqliteAiOutputs(provider.GetRequiredService<SqliteStateDatabase>()));
        }
        else if (services.TryAddPostgresStateDatabase(configuration))
        {
            // foundry.storage.mode postgresql: the journal and the outputs in the database every replica shares (#618).
            services.TryAddSingleton<IAiUsageJournalGateway>(provider =>
                new PostgresAiUsageJournal(provider.GetRequiredService<PostgresStateDatabase>(), provider.GetService<TimeProvider>() ?? TimeProvider.System));
            services.TryAddSingleton<IAiOutputsGateway>(provider => new PostgresAiOutputs(provider.GetRequiredService<PostgresStateDatabase>()));
        }
        else
        {
            services.TryAddSingleton<IAiUsageJournalGateway>(provider =>
                new FileAiUsageJournal(StoresModule.DecisionsDirectoryOf(configuration), provider.GetService<TimeProvider>() ?? TimeProvider.System));
            services.TryAddSingleton<IAiOutputsGateway>(_ => new FileAiOutputs(StoresModule.DecisionsDirectoryOf(configuration)));
        }

        services.AddTeamFolder(configuration);
        return services;
    }

    /// <summary>The start check of the AI settings, to await before the host serves: a setting that cannot be used throws, naming it.</summary>
    public static Func<CancellationToken, Task> StartCheckOf(IServiceProvider services) => services.GetRequiredService<AiStartCheck>().RunAsync;

    /// <summary>
    /// The use cases of the AI engines (E4.5, §11 Audit): those a team space reads with the provider it chose, and the
    /// providers and usage the administrator reads. The adapters come from <see cref="AddAiModule"/>.
    /// </summary>
    public static IServiceCollection AddAiUseCases(this IServiceCollection services)
    {
        services.TryAddSingleton<ITeamSpaceSettings, TeamSpaceSettings>();
        services.TryAddSingleton<IAiChoices, TeamAiChoices>();
        services.TryAddSingleton<ITeamSpaceSkills, TeamSpaceSkills>();
        services.TryAddSingleton<ITeamSkills, TeamSkillFiles>();
        services.TryAddSingleton<ListAiEnginesUseCase>();
        services.TryAddSingleton<ListAiProvidersUseCase>();
        // One journal, one instance per process: the read port is the same instance as the gateway.
        services.TryAddSingleton<IKeptAiUsageGateway>(provider => provider.GetRequiredService<IAiUsageJournalGateway>());
        services.TryAddSingleton<ListAiUsageUseCase>();
        return services;
    }

    private static InstanceAiEngines Engines(IConfiguration configuration)
    {
        var engines = new List<IAiEngineGateway>
        {
            new CopilotCliEngine(
                new CopilotCliEngineOptions(
                    Text(configuration, "foundry.ai.copilot-cli.command"),
                    Text(configuration, "foundry.ai.copilot-cli.model"),
                    Read("foundry.ai.copilot-cli.timeout", () => FoundrySettings.Duration(configuration, "foundry.ai.copilot-cli.timeout", "60s")),
                    Read("foundry.ai.copilot-cli.concurrent-runs", () => FoundrySettings.Number(configuration, "foundry.ai.copilot-cli.concurrent-runs", CopilotCliEngine.ConcurrentRuns))),
                ConfiguredSpaces.Of(CopilotSpaces, Text(configuration, CopilotSpaces) ?? "*")),
        };
        if (Text(configuration, "foundry.ai.openai.url") is { } url)
        {
            engines.Add(new OpenAiCompatibleEngine(
                new OpenAiEngineOptions(
                    Read("foundry.ai.openai.url", () => new Uri(url, UriKind.RelativeOrAbsolute)),
                    Text(configuration, "foundry.ai.openai.model"),
                    Text(configuration, "foundry.ai.openai.key-path"),
                    Read("foundry.ai.openai.timeout", () => FoundrySettings.Duration(configuration, "foundry.ai.openai.timeout", "30s")),
                    Read("foundry.ai.openai.concurrent-calls", () => FoundrySettings.Number(configuration, "foundry.ai.openai.concurrent-calls", 4))),
                ConfiguredSpaces.Of(OpenAiSpaces, Text(configuration, OpenAiSpaces) ?? string.Empty)));
        }

        return new InstanceAiEngines(engines);
    }

    /// <summary>A setting read; one that cannot be read (a number, a duration or a URL that is none) stops the start naming it.</summary>
    private static T Read<T>(string name, Func<T> read)
    {
        try
        {
            return read();
        }
        catch (Exception unusable) when (unusable is FormatException or OverflowException or UriFormatException or ArgumentException)
        {
            throw new ArgumentException($"{name} cannot be read: {unusable.Message}", name, unusable);
        }
    }

    /// <summary>A setting's text; an empty value is a missing one, as SmallRye Config reads it.</summary>
    private static string? Text(IConfiguration configuration, string name) =>
        FoundrySettings.Text(configuration, name) is { Length: > 0 } text ? text : null;
}
