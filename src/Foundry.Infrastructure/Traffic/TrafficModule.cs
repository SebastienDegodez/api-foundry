using Foundry.Application.Shared;
using Foundry.Application.TeamSpace;
using Foundry.Application.TeamSpace.Published;
using Foundry.Application.Traffic;
using Foundry.Application.Traffic.Published;
using Foundry.Domain.Traffic;
using Foundry.Infrastructure.Access;
using Foundry.Infrastructure.Settings;
using Foundry.Infrastructure.TeamContext;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Foundry.Infrastructure.Traffic;

/// <summary>
/// Composition of Traffic observation outside the OTLP receiver: its use cases wired to the administrator's token file
/// (<c>foundry.traffic.tokens-path</c>), the OTLP readers of protobuf and JSON, the bounded queue between reception and
/// keeping (<c>foundry.traffic.queue-spans</c>) and the exchange log, both kept in the replica's memory, the system clock.
/// Each team's traffic settings (body aliases, retention, reception switched off) are read from its
/// <c>.foundry/config.yaml</c> under <c>foundry.team-spaces.directory</c> (<c>FOUNDRY_TEAM_SPACES_DIRECTORY</c>, else
/// <c>team-spaces</c>) by <see cref="FileSystemTeamFolder"/> (<see cref="TeamSpaceModule"/>).
/// </summary>
public static class TrafficModule
{
    private const string QueueSpans = "foundry.traffic.queue-spans";

    public static IServiceCollection AddTrafficModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.TryAddSingleton(TimeProvider.System);
        // A2.2: the token of a team space archived designates none.
        services.AddSpaceArchives(configuration);
        services.TryAddSingleton<ITrafficTokensGateway>(provider => new TokensOfOpenSpaces(
            ConfiguredTrafficTokens.Read(FoundrySettings.Text(configuration, "foundry.traffic.tokens-path")), provider.GetRequiredService<IArchivedSpaces>()));
        services.AddTeamFolder(configuration);
        services.TryAddSingleton<ITeamSpaceTrafficSettings, TeamSpaceTrafficSettings>();
        services.TryAddSingleton<ITrafficSettings, TrafficSettingsOfTeam>();
        services.TryAddSingleton<IExchangeLog>(_ => new InMemoryExchangeLog(
            FoundrySettings.Number(configuration, "foundry.traffic.receptions-per-team-space", 1000),
            FoundrySettings.LargeNumber(configuration, "foundry.traffic.characters-per-team-space", 8_388_608),
            FoundrySettings.LargeNumber(configuration, "foundry.traffic.characters-all-team-spaces", 33_554_432)));
        services.TryAddSingleton(_ => TrafficQueue(FoundrySettings.Number(configuration, QueueSpans, 4096)));
        services.TryAddSingleton<ITraceReaderGateway, OtlpTraces>();
        services.TryAddSingleton<IngestTracesUseCase>();
        services.TryAddSingleton<KeepQueuedTracesUseCase>();
        services.TryAddSingleton<ForgetExpiredTrafficUseCase>();
        services.TryAddSingleton<SummarizeTrafficReceptionUseCase>();
        services.TryAddSingleton<IObservedTraffic, TrafficObservations>();
        services.TryAddSingleton<ListObservedExchangesUseCase>();
        return services;
    }

    /// <summary>
    /// The queue between reception and keeping, of <c>foundry.traffic.queue-spans</c> spans: built when the receiver
    /// starts, a capacity below 1 stops the start, naming the setting.
    /// </summary>
    public static ITrafficQueue TrafficQueue(int spans)
    {
        if (spans < 1)
        {
            throw new ArgumentException($"{QueueSpans} (FOUNDRY_TRAFFIC_QUEUE_SPANS) must be at least 1 span, not {spans}", nameof(spans));
        }

        return new InMemoryTrafficQueue(new QueueCapacity(new SpanCount(spans)));
    }
}
