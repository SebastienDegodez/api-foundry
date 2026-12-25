using Foundry.Domain.Catalogue;
using Foundry.Application.Catalogue;
using Foundry.Application.Catalogue.Published;
using Foundry.Application.ClientGeneration;
using Foundry.Application.ContractAudits;
using Foundry.Application.ContractAudits.Published;
using Foundry.Application.Design.Published;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.AzureDevOps;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.ContractCompatibility;
using Foundry.Infrastructure.DomainEvents;
using Foundry.Infrastructure.Forges;
using Foundry.Application.TeamSpace.Published;
using Foundry.Infrastructure.FoundryInstances;
using Foundry.Infrastructure.GitHub;
using Foundry.Infrastructure.Settings;
using Foundry.Infrastructure.Stores;
using Foundry.SharedKernel.Events;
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
        services.TryAddSingleton<ISdkProjectsGateway>(provider => new KiotaSdkProjects(kiota.GenerateAsync, provider.GetRequiredService<IPinnedClientGenerator>(),
            SdkRegenerationSettings.Of(GitHubWorkflows.AddressOf(configuration))));
        services.TryAddSingleton<ISdkInitialisationsGateway>(provider => new ForgeSdkInitialisations(
            ForgesModule.SdkForgesOf(provider.GetRequiredService<GitHubAccess>(), provider.GetRequiredService<AzureDevOpsAccess>()), provider.GetRequiredService<ITeamSpaceSettings>(),
            provider.GetRequiredService<GitHubAccess>().Web));
        services.TryAddSingleton<ISdkRepositoryStatesGateway>(provider => provider.GetRequiredService<ISdkInitialisationsGateway>());
        services.TryAddSingleton<InitialiseSdkRepositoryUseCase>();
        services.AddSdkRegeneration(configuration);
        services.TryAddSingleton<GiveSdkRepositoryUseCase>();
        services.TryAddSingleton<ListSdkRepositoriesUseCase>();
        services.TryAddSingleton<ReadApiSdkRepositoriesUseCase>();
        return services;
    }

    /// <summary>
    /// The regeneration of an SDK by the CI of its repository (EP-007): the contracts in force followed at each pass of the
    /// catalogue and journaled, the CI told of each new one through the in-house dispatcher, and the contract it then reads. The
    /// person who asks (<c>IUserAuthorization</c>) is the host's.
    /// </summary>
    private static void AddSdkRegeneration(this IServiceCollection services, IConfiguration configuration)
    {
        if (services.TryAddDatabaseOfState(configuration))
        {
            services.TryAddSingleton<ISdkContractImportJournalGateway>(provider =>
                new DatabaseSdkContractImports(provider.GetRequiredService<IStateDatabase>(), provider.GetRequiredService<TimeProvider>()));
        }

        services.TryAddSingleton<ISdkContractImportJournalGateway>(provider =>
            new FileSdkContractImports(StoresModule.DecisionsDirectoryOf(configuration), provider.GetRequiredService<TimeProvider>()));
        services.TryAddSingleton<ISdkContractImportsGateway>(provider => provider.GetRequiredService<ISdkContractImportJournalGateway>());
        services.TryAddSingleton<ISdkContractsInForce>(provider => new CatalogueSdkContractsInForce(provider.GetRequiredService<IContractsInForce>()));
        services.TryAddSingleton<ISdkContractOriginsGateway>(OriginsOf);
        services.TryAddSingleton<ISdkRegenerationsGateway>(provider => new ForgeSdkRegenerations(ForgesModule.SdkContractForgesOf(provider.GetRequiredService<GitHubAccess>())));
        services.TryAddSingleton<ISdkRepositoryIdentitiesGateway>(provider => new ForgeSdkRepositoryIdentities(
            provider.GetRequiredService<ISdkRepositoriesGateway>(), ForgesModule.SdkContractForgesOf(provider.GetRequiredService<GitHubAccess>())));
        services.AddDomainEventsModule();
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IDomainEventHandler<SdkContractImported>, RequestSdkRegenerationHandler>());
        // One scope is one pass: what it reads of Microcks and the commits it looks for are counted there, what it found kept.
        services.TryAddSingleton(provider => new SdkContractSearches(provider.GetRequiredService<TimeProvider>()));
        services.TryAddSingleton<SdkReplacementsTold>();
        services.TryAddScoped<ISdkContractSources>(provider => new SdkContractSourcesOfAPass(
            provider.GetRequiredService<ISdkContractsInForce>(), OriginsOf(provider), provider.GetRequiredService<ISdkRepositoryIdentitiesGateway>(), provider.GetRequiredService<SdkContractSearches>()));
        services.TryAddScoped<FollowSdkContractsUseCase>();
        services.TryAddSingleton<ReadSdkContractUseCase>();
        services.TryAddSingleton<ReadSdkContractFileUseCase>();
    }

    private static ForgeSdkContractOrigins OriginsOf(IServiceProvider provider) => new(
        ForgesModule.SdkContractForgesOf(provider.GetRequiredService<GitHubAccess>()),
        provider.GetRequiredService<IDesignOwnedApis>(), provider.GetRequiredService<IContractIdentities>());

    /// <summary>
    /// What the pass of the catalogue does for the SDK repositories, once the catalogue is kept (EP-007): follow the contracts in
    /// force, in a scope of its own, which the handlers of the event are of. Its failures are thrown for the log of the pass, a
    /// repository replaced by another only the first time (<see cref="SdkReplacementsTold"/>).
    /// </summary>
    public static Func<PassId, CancellationToken, Task> FollowingPassOf(IServiceProvider provider)
    {
        var scopes = provider.GetRequiredService<IServiceScopeFactory>();
        var told = provider.GetRequiredService<SdkReplacementsTold>();
        return async (pass, stopping) =>
        {
            await using var scope = scopes.CreateAsyncScope();
            try
            {
                await scope.ServiceProvider.GetRequiredService<FollowSdkContractsUseCase>().HandleAsync(new FollowSdkContractsCommand(pass), stopping);
            }
            catch (AggregateException failed)
            {
                if (told.StillToTell(failed) is { Count: > 0 } left)
                {
                    throw new AggregateException(left);
                }
            }
        };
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
    /// What is to regenerate in the SDK repository at <paramref name="repository"/> for <c>foundry client generate --project</c>
    /// (EP-007): the contract Foundry imported asked of this instance, Kiota looked for in this PATH.
    /// </summary>
    public static PlanSdkRegenerationUseCase PlanningProject(FoundryInstance foundry, string? path, string repository) =>
        new(new SdkCheckoutFolder(repository), new PortalSdkContracts(foundry, PointedAt), new KiotaOnPath(path));

    /// <summary>The contract as the Catalogue points it at its mock, as the one of the initialisation was; none when it cannot be read.</summary>
    private static string? PointedAt(string contract, MockAddress mock)
    {
        try
        {
            return new YamlMockServedContracts().PointedAt(contract, mock);
        }
        catch (CatalogueContractUnavailableException)
        {
            return null;
        }
    }

    /// <summary>Has the Kiota of this PATH write the code of the SDK, then writes it, its contract and its manifest in the repository; nothing for a plan without a contract.</summary>
    public static Task RegenerateAsync(SdkRegenerationPlanViewModel plan, string? path, string repository, CancellationToken cancellationToken) =>
        RegenerateAsync(plan, new KiotaOnPath(path).GenerateAsync, repository, cancellationToken);

    internal static async Task RegenerateAsync(
        SdkRegenerationPlanViewModel plan, Func<ApiClientPlanViewModel, string, CancellationToken, Task> generate, string repository, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(plan);
        if (plan.Contract is not { } contract)
        {
            return;
        }

        var generated = await KiotaSdkProjects.GeneratedAsync(generate, SdkProject.Of(contract.Api.Name), contract, GeneratorVersion.Of(plan.GeneratorVersion), cancellationToken);
        await new SdkCheckoutFolder(repository).WriteAsync(plan, contract, generated, cancellationToken);
    }

    /// <summary>
    /// The analysis of a migration for <c>foundry migrate</c> (FR-505): Kiota and dotnet looked for in this PATH, the changes and
    /// the contract asked of this instance, the lock and the code read in the repository at <paramref name="repository"/>, which
    /// nothing is written in; what the published guides make of the calls is only proposed (<see cref="ApplyAsync"/>).
    /// </summary>
    public static ListTouchedCallsUseCase Migrating(FoundryInstance foundry, string? path, string repository) =>
        new(new PinnedKiota(), new KiotaOnPath(path), new KiotaLockFiles(repository),
            new PortalMigrationSources(foundry, new ContractOperationsDescriptions(new YamlContractDescriptions())), new DotnetConsumerCompilations(path, repository));

    /// <summary>
    /// Writes the fixes of an analysis in the repository at <paramref name="repository"/> (FR-505, <c>--apply</c>): exactly those
    /// it proposed, all of them or none. Refused with <see cref="FixesNotWrittenException"/>.
    /// </summary>
    public static Task ApplyAsync(TouchedCallsViewModel touched, string repository, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(touched);
        return new FixedRepositoryFiles(repository).WriteAsync(touched.Files, cancellationToken);
    }
}
