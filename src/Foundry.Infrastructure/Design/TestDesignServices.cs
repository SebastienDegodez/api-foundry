using Foundry.Application.Design;
using Foundry.Application.Shared.Design;
using Foundry.Application.Shared.TeamContext;
using Foundry.Application.TeamSpace;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.Design;
using Foundry.Infrastructure.Microcks;
using Foundry.Infrastructure.OpenApi;
using Foundry.Infrastructure.Plugin;
using Foundry.Infrastructure.Settings;
using Foundry.Infrastructure.TeamContext;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// Composition of the input contracts of Test design (E1.1, E1.11): the OpenAPI reader, the algorithm catalogue (the core's algorithms, then the plugins
/// the host registers as <see cref="IDesignAlgorithm"/>) with each team's switches read from its folder, and Microcks' imported APIs read with the
/// read-only service account (<c>foundry.microcks.url</c>, <c>client-id</c> default <c>foundry-reader</c>, <c>client-secret-path</c>, <c>token-url</c>,
/// <c>timeout</c> default 2 s; the importers' repositories named on <c>foundry.github.url</c> and <c>foundry.azure-devops.url</c>). No Microcks address:
/// every read of Microcks is unavailable.
/// </summary>
public static class TestDesignServices
{
    /// <summary>The default timeout of a read of Microcks: 2 s.</summary>
    public static readonly TimeSpan StandardMicrocksTimeout = TimeSpan.FromSeconds(2);

    public static IServiceCollection AddFoundryContracts(this IServiceCollection services, IConfiguration configuration)
    {
        services.TryAddSingleton<IContractReaderGateway, OpenApiContractReader>();
        services.TryAddSingleton(_ => MicrocksContracts(configuration));
        services.TryAddSingleton<InspectContractUseCase>();
        services.TryAddSingleton<RetrieveImportedContractUseCase>();
        services.AddFoundryTeamFolder(configuration);
        services.TryAddSingleton<IAlgorithmDeclarationsGateway>(provider => new RegisteredAlgorithmDeclarations(provider.GetServices<IDesignAlgorithm>()));
        services.TryAddSingleton(provider => new LoadAlgorithmCatalogUseCase(provider.GetRequiredService<IAlgorithmDeclarationsGateway>()).Handle(new LoadAlgorithmCatalogQuery()));
        services.TryAddSingleton<ITeamSpaceSettings, TeamSpaceSettings>();
        services.TryAddSingleton<IDisabledAlgorithms, TeamDisabledAlgorithms>();
        services.TryAddSingleton<ListAlgorithmsUseCase>();
        return services;
    }

    /// <summary>The address of Microcks the instance reads (<c>foundry.microcks.url</c>), if any; empty is none.</summary>
    public static string? MicrocksUrlOf(IConfiguration configuration) =>
        FoundrySettings.Text(configuration, "foundry.microcks.url")?.Trim() is { Length: > 0 } url ? url : null;

    /// <summary>The client id of Foundry's read-only service account on Microcks.</summary>
    public static string MicrocksClientIdOf(IConfiguration configuration) =>
        FoundrySettings.Text(configuration, "foundry.microcks.client-id") is { Length: > 0 } clientId ? clientId : "foundry-reader";

    /// <summary>How long Foundry waits for Microcks.</summary>
    public static TimeSpan MicrocksTimeoutOf(IConfiguration configuration) =>
        FoundrySettings.Duration(configuration, "foundry.microcks.timeout", StandardMicrocksTimeout);

    private static IMicrocksContractsGateway MicrocksContracts(IConfiguration configuration)
    {
        if (MicrocksUrlOf(configuration) is not { } url)
        {
            return new NoMicrocks();
        }

        var tokenUrl = FoundrySettings.Text(configuration, "foundry.microcks.token-url") is { Length: > 0 } token ? new Uri(token) : null;
        var reader = MicrocksServiceAccount.WithSecretFile(tokenUrl, MicrocksClientIdOf(configuration),
            FoundrySettings.Text(configuration, "foundry.microcks.client-secret-path") is { Length: > 0 } secret ? secret : null);
        var repositories = new ImporterRepositories(
            new Uri(FoundrySettings.Text(configuration, "foundry.github.url") ?? "https://api.github.com"),
            new Uri(FoundrySettings.Text(configuration, "foundry.azure-devops.url") ?? "https://dev.azure.com"));
        return new MicrocksRestContracts(new Uri(url), MicrocksTimeoutOf(configuration), reader, repositories, new ConsoleImporterLog());
    }
}
