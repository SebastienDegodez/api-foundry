using Foundry.Application.Proposal;
using Foundry.Infrastructure.Design;
using Foundry.Infrastructure.Microcks;
using Foundry.Infrastructure.Settings;
using Foundry.Infrastructure.Stores;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Foundry.Infrastructure.Proposal;

/// <summary>
/// Composition of the reading of Microcks for the delivered examples (FR-104, EP-001-S12): Microcks at
/// <c>foundry.microcks.url</c>, read with Foundry's read-only service account (<c>foundry.microcks.token-url</c>,
/// <c>foundry.microcks.client-id</c>, <c>foundry.microcks.client-secret-path</c>) within <c>foundry.microcks.timeout</c>,
/// none without an address; the store of the last reading of each team space; and the use case the projection runs.
/// </summary>
public static class MicrocksReadingServices
{
    public static IServiceCollection AddFoundryMicrocksReadings(this IServiceCollection services, IConfiguration configuration)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddFoundryStores(configuration);
        services.TryAddSingleton(_ => MicrocksOf(configuration));
        services.TryAddSingleton<ReadMicrocksExamplesUseCase>();
        return services;
    }

    private static IMicrocksExamplesGateway MicrocksOf(IConfiguration configuration)
    {
        if (TestDesignServices.MicrocksUrlOf(configuration) is not { } url)
        {
            return new NoMicrocks();
        }

        var tokenUrl = FoundrySettings.Text(configuration, "foundry.microcks.token-url") is { Length: > 0 } token ? new Uri(token) : null;
        var account = MicrocksServiceAccount.WithSecretFile(tokenUrl, TestDesignServices.MicrocksClientIdOf(configuration),
            FoundrySettings.Text(configuration, "foundry.microcks.client-secret-path") is { Length: > 0 } secret ? secret : null);
        return new MicrocksRestExamples(new Uri(url), TestDesignServices.MicrocksTimeoutOf(configuration), account);
    }
}
