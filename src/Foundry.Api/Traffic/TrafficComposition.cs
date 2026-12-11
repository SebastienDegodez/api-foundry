using Foundry.Application.Design;
using Foundry.Application.Traffic;
using Foundry.Infrastructure.Traffic;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Foundry.Api.Traffic;

/// <summary>
/// Composition root of the traffic reception (E2.1, E2.7): Traffic observation as Infrastructure composes it, and the OTLP
/// receiver started with the host, which keeps every export it queued and, every ten minutes, counts the traffic it received
/// (Test design's <see cref="CountObservedTrafficUseCase"/>, once more at a clean stop) then forgets the expired traffic.
/// </summary>
internal static class TrafficComposition
{
    public static IServiceCollection AddFoundryTraffic(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddFoundryTrafficObservation(configuration);
        services.TryAddSingleton(_ => OtlpLimits.From(configuration));
        services.TryAddSingleton(provider => new OtlpReceiver(
            provider.GetRequiredService<IngestTracesUseCase>(), provider.GetRequiredService<KeepQueuedTracesUseCase>(),
            provider.GetRequiredService<ForgetExpiredTrafficUseCase>(), provider.GetRequiredService<CountObservedTrafficUseCase>(),
            provider.GetRequiredService<ITrafficTokensGateway>(),
            provider.GetRequiredService<OtlpLimits>(), provider.GetRequiredService<TimeProvider>(),
            provider.GetRequiredService<ILoggerFactory>()));
        services.AddHostedService(provider => provider.GetRequiredService<OtlpReceiver>());
        return services;
    }
}
