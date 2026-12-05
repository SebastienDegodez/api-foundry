using Foundry.Application.Shared.Traffic;
using Foundry.Application.Traffic;
using Foundry.Domain.Traffic;
using Foundry.Infrastructure.Traffic;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Foundry.Api.Traffic;

/// <summary>
/// Composition root of the traffic reception (E2.1, E2.7), the part of Java's <c>TrafficWiring</c> the OTLP receiver
/// needs: Traffic observation's use cases wired to the administrator's token file (<c>foundry.traffic.tokens-path</c>),
/// the OTLP readers of protobuf and JSON, the bounded queue between reception and keeping
/// (<c>foundry.traffic.queue-spans</c>) and the exchange log, both kept in the replica's memory, the system clock; the
/// receiver started with the host, which keeps every export it queued and, every ten minutes, forgets the expired
/// traffic. The teams' <c>.foundry/config.yaml</c> (Java's <c>FileSystemTeamFolder</c>) comes with the team context: until
/// then every team space has the standard settings, the path Java takes for a team that sets none, with a warning at
/// startup when a team-spaces directory is configured.
/// </summary>
internal static class TrafficComposition
{
    private const string QueueSpans = "foundry.traffic.queue-spans";

    public static IServiceCollection AddFoundryTraffic(this IServiceCollection services, IConfiguration configuration)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton<ITrafficTokensGateway>(_ => ConfiguredTrafficTokens.Read(FoundrySettings.Text(configuration, "foundry.traffic.tokens-path")));
        services.TryAddSingleton<ITeamTrafficSettingsGateway>(provider => new StandardTeamTrafficSettings(
            FoundrySettings.Text(configuration, StandardTeamTrafficSettings.TeamSpacesDirectory),
            provider.GetRequiredService<ILogger<StandardTeamTrafficSettings>>()));
        services.TryAddSingleton<IExchangeLog>(_ => new InMemoryExchangeLog(
            FoundrySettings.Int(configuration, "foundry.traffic.receptions-per-team-space", 1000),
            FoundrySettings.Long(configuration, "foundry.traffic.characters-per-team-space", 8_388_608),
            FoundrySettings.Long(configuration, "foundry.traffic.characters-all-team-spaces", 33_554_432)));
        services.TryAddSingleton(_ => TrafficQueue(FoundrySettings.Int(configuration, QueueSpans, 4096)));
        services.TryAddSingleton<ITraceReaderGateway, OtlpTraces>();
        services.TryAddSingleton(provider => new IngestTracesUseCase(
            provider.GetRequiredService<ITrafficTokensGateway>(), provider.GetRequiredService<ITeamTrafficSettingsGateway>(),
            provider.GetRequiredService<ITraceReaderGateway>(), provider.GetRequiredService<ITrafficQueue>()));
        services.TryAddSingleton(provider => new KeepQueuedTracesUseCase(
            provider.GetRequiredService<ITrafficQueue>(), provider.GetRequiredService<ITeamTrafficSettingsGateway>(),
            provider.GetRequiredService<IExchangeLog>(), provider.GetRequiredService<TimeProvider>()));
        services.TryAddSingleton(provider => new ForgetExpiredTrafficUseCase(
            provider.GetRequiredService<ITeamTrafficSettingsGateway>(), provider.GetRequiredService<IExchangeLog>(),
            provider.GetRequiredService<TimeProvider>()));
        services.TryAddSingleton(_ => OtlpLimits.From(configuration));
        services.TryAddSingleton(provider => new OtlpReceiver(
            provider.GetRequiredService<IngestTracesUseCase>(), provider.GetRequiredService<KeepQueuedTracesUseCase>(),
            provider.GetRequiredService<ForgetExpiredTrafficUseCase>(), provider.GetRequiredService<ITrafficTokensGateway>(),
            provider.GetRequiredService<OtlpLimits>(), provider.GetRequiredService<TimeProvider>(),
            provider.GetRequiredService<ILoggerFactory>()));
        services.AddHostedService(provider => provider.GetRequiredService<OtlpReceiver>());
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
