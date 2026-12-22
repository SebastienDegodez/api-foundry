using Foundry.Application.Catalogue.Published;
using Foundry.Application.ClientGeneration;
using Foundry.Application.ContractAudits;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.ContractCompatibility;
using Foundry.Infrastructure.Forges;
using Foundry.Application.TeamSpace.Published;
using Foundry.Infrastructure.FoundryInstances;
using Foundry.Infrastructure.GitHub;
using Foundry.Infrastructure.Settings;
using Foundry.Infrastructure.Stores;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// Composition of the generation of typed clients by Kiota (FR-401, FR-410, FR-411, EP-004-S02): for the HTTP host, the
/// generator Foundry pins and the packages of its client (<see cref="ReadClientGeneratorUseCase"/>, the « SDK » tab); for
/// the command line, the plan of a client (<see cref="PlanApiClientUseCase"/>: Kiota found in the PATH, the contract the
/// catalogue of the Foundry instance serves to the person) and its writing by Kiota; the SDK repositories the administrators
/// give to Foundry (EP-007).
/// </summary>
public static class ClientGenerationModule
{
    public static IServiceCollection AddClientGenerationModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.TryAddSingleton<IPinnedClientGenerator, PinnedKiota>();
        services.TryAddSingleton<IGeneratorProofs, PublishedKiotaProof>();
        services.TryAddSingleton(provider => new ReadClientGeneratorUseCase(
            provider.GetRequiredService<IPinnedClientGenerator>(),
            provider.GetRequiredService<IGeneratorProofs>(),
            FoundrySettings.Duration(configuration, CatalogueModule.StaleAfter, CatalogueModule.StandardStaleAfter),
            provider.GetRequiredService<TimeProvider>()));
        // EP-007: the SDK repositories the administrators give to Foundry, kept in the files of the instance or its database,
        // their rights and content read on their forge as Foundry's application.
        services.AddForgesModule(configuration);
        if (services.TryAddDatabaseOfState(configuration))
        {
            services.TryAddSingleton<ISdkRepositoryWriterGateway>(provider => new DatabaseSdkRepositories(provider.GetRequiredService<IStateDatabase>()));
        }

        services.TryAddSingleton<ISdkRepositoryWriterGateway>(_ => new FileSdkRepositories(StoresModule.DecisionsDirectoryOf(configuration)));
        services.TryAddSingleton<ISdkRepositoriesGateway>(provider => provider.GetRequiredService<ISdkRepositoryWriterGateway>());
        // A5.2: the SDK repositories of an API private to other teams are not read; the catalogue says who sees it.
        services.TryAddSingleton<ISdkApiSightingsGateway>(provider => new CatalogueSdkApiSightings(provider.GetRequiredService<ISeenApis>()));
        // EP-007: the initialisation of an SDK repository by its owner team: the Kiota the instance runs, found in its PATH (the
        // image embeds the binary of the version pinned), the model of the project, and the pull request on the forge.
        var kiota = new KiotaOnPath(Environment.GetEnvironmentVariable("PATH"));
        services.TryAddSingleton<ISdkInitialisationSources>(provider => new CatalogueSdkSources(
            provider.GetRequiredService<IOwnedContracts>(), provider.GetRequiredService<IPinnedClientGenerator>(), kiota));
        services.TryAddSingleton<ISdkApiOwners>(provider => provider.GetRequiredService<ISdkInitialisationSources>());
        services.TryAddSingleton<ISdkProjectsGateway>(provider => new KiotaSdkProjects(kiota.GenerateAsync, provider.GetRequiredService<IPinnedClientGenerator>()));
        services.TryAddSingleton<ISdkInitialisationsGateway>(provider => new ForgeSdkInitialisations(
            ForgesModule.SdkForgesOf(provider.GetRequiredService<GitHubAccess>()), provider.GetRequiredService<ITeamSpaceSettings>(),
            provider.GetRequiredService<GitHubAccess>().Web));
        services.TryAddSingleton<ISdkRepositoryStatesGateway>(provider => provider.GetRequiredService<ISdkInitialisationsGateway>());
        services.TryAddSingleton<InitialiseSdkRepositoryUseCase>();
        services.TryAddSingleton<GiveSdkRepositoryUseCase>();
        services.TryAddSingleton<ListSdkRepositoriesUseCase>();
        services.TryAddSingleton<ReadApiSdkRepositoriesUseCase>();
        return services;
    }

    /// <summary>
    /// The plan of a client for <c>foundry client generate</c>: Kiota looked for in this PATH, the contract asked of this
    /// instance, its operations read by the published reader of Contract governance, the lock of Kiota read in the
    /// repository at <paramref name="repository"/>.
    /// </summary>
    public static PlanApiClientUseCase Planning(FoundryInstance foundry, string? path, string repository) =>
        new(new PinnedKiota(), new KiotaOnPath(path), new PortalClientContracts(foundry, new ContractOperationsDescriptions(new YamlContractDescriptions())), new KiotaLockFiles(repository));

    /// <summary>Has the Kiota of this PATH write the client of the plan in the repository at <paramref name="repository"/>.</summary>
    public static Task GenerateAsync(ApiClientPlanViewModel plan, string? path, string repository, CancellationToken cancellationToken) =>
        new KiotaOnPath(path).GenerateAsync(plan, repository, cancellationToken);

    /// <summary>
    /// The analysis of a migration for <c>foundry migrate</c> (FR-505): Kiota and dotnet looked for in this PATH, the changes and
    /// the contract asked of this instance, the lock and the code read in the repository at <paramref name="repository"/>, which
    /// nothing is written in.
    /// </summary>
    public static ListTouchedCallsUseCase Migrating(FoundryInstance foundry, string? path, string repository) =>
        new(new PinnedKiota(), new KiotaOnPath(path), new KiotaLockFiles(repository),
            new PortalMigrationSources(foundry, new ContractOperationsDescriptions(new YamlContractDescriptions())), new DotnetConsumerCompilations(path, repository));
}
