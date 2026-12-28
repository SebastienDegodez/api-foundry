using Foundry.Domain.Catalogue;
using Foundry.Application.Catalogue;
using Foundry.Application.Catalogue.Published;
using Foundry.Application.ClientGeneration;
using Foundry.Application.ClientGeneration.Published;
using Foundry.Application.Access.Published;
using Foundry.Application.ContractAudits;
using Foundry.Application.ContractAudits.Published;
using Foundry.Application.Design.Published;
using Foundry.Application.Shared;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Access;
using Foundry.Infrastructure.AzureDevOps;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.ContractCompatibility;
using Foundry.Infrastructure.DomainEvents;
using Foundry.Infrastructure.Forges;
using Foundry.Application.TeamSpace.Published;
using Foundry.Toolkit.FoundryInstances;
using Foundry.Infrastructure.GitHub;
using Foundry.Toolkit.Settings;
using Foundry.Infrastructure.Stores;
using Foundry.SharedKernel.Events;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// Composition of the generation of typed clients by Kiota (FR-401, FR-410, FR-411, EP-004-S02): for the HTTP host, the
/// generator Foundry pins and the packages of its client (<see cref="ReadClientGeneratorUseCase"/>, the « SDK » tab); for
/// the command line, the plan of a client (<see cref="PlanApiClientUseCase"/>: the Kiota the command line carries, the contract the
/// catalogue of the Foundry instance serves to the person) and its writing by Kiota; the SDK repositories the administrators
/// give to Foundry (EP-007).
/// </summary>
public static class ClientGenerationModule
{
    public static IServiceCollection AddClientGenerationModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.TryAddSingleton<IPinnedClientGenerator, PinnedKiota>();
        services.TryAddSingleton<IGeneratorProofs, PublishedKiotaProof>();
        services.TryAddSingleton(_ => OfferedLanguagesSetting.Of(configuration));
        services.TryAddSingleton(provider => new ReadClientGeneratorUseCase(
            provider.GetRequiredService<IPinnedClientGenerator>(),
            provider.GetRequiredService<IGeneratorProofs>(),
            provider.GetRequiredService<OfferedLanguages>(),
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
        services.TryAddSingleton<IGivenSdkRepositories>(provider => new GivenSdkRepositories(provider.GetRequiredService<ISdkRepositoriesGateway>()));
        // A5.2: the SDK repositories of an API private to other teams are not read; the catalogue says who sees it.
        services.TryAddSingleton<ISdkApiSightingsGateway>(provider => new CatalogueSdkApiSightings(
            provider.GetRequiredService<ISeenApis>(), provider.GetRequiredService<IContractsInForce>()));
        // EP-007: the initialisation of an SDK repository by its owner team: the Kiota the instance runs, found in its PATH (the
        // image embeds the binary of the version pinned), the model of the project, and the pull request on the forge.
        var path = Environment.GetEnvironmentVariable("PATH");
        var kiota = new KiotaOnPath(path);
        services.TryAddSingleton<ISdkInitialisationSources>(provider => new CatalogueSdkSources(
            provider.GetRequiredService<IOwnedContracts>(), provider.GetRequiredService<IPinnedClientGenerator>(), kiota, provider.GetRequiredService<OfferedLanguages>()));
        services.TryAddSingleton<ISdkApiOwners>(provider => provider.GetRequiredService<ISdkInitialisationSources>());
        services.TryAddSingleton<ISdkProjectsGateway>(provider => new KiotaSdkProjects((plan, repository, token) => GenerateAsync(plan, path, repository, token), provider.GetRequiredService<IPinnedClientGenerator>(),
            SdkRegenerationSettings.Of(GitHubWorkflows.AddressOf(configuration))));
        services.TryAddSingleton(provider => new ForgeSdkInitialisations(
            ForgesModule.SdkForgesOf(provider.GetRequiredService<GitHubAccess>(), provider.GetRequiredService<AzureDevOpsAccess>()), provider.GetRequiredService<ITeamSpaceSettings>(),
            provider.GetRequiredService<GitHubAccess>().Web));
        services.TryAddSingleton<ISdkRepositoryStatesGateway>(provider => provider.GetRequiredService<ForgeSdkInitialisations>());
        services.TryAddSingleton(provider => new KeptSdkRepositoryStates(
            new RegeneratedSdkRepositoryStates(provider.GetRequiredService<ISdkRepositoryStatesGateway>(),
                ForgesModule.SdkForgesOf(provider.GetRequiredService<GitHubAccess>(), provider.GetRequiredService<AzureDevOpsAccess>())), provider.GetRequiredService<TimeProvider>()));
        services.TryAddSingleton<ISdkInitialisationsGateway>(provider => new ToldSdkInitialisations(
            provider.GetRequiredService<ForgeSdkInitialisations>(), provider.GetRequiredService<KeptSdkRepositoryStates>()));
        services.TryAddSingleton<InitialiseSdkRepositoryUseCase>();
        services.AddSdkRegeneration(configuration);
        services.TryAddSingleton<ISdkGiftSources>(provider => new SdkGiftSources(provider.GetRequiredService<OfferedLanguages>(), provider.GetRequiredService<ISdkPipelineRevocations>()));
        services.TryAddSingleton<GiveSdkRepositoryUseCase>();
        services.TryAddSingleton(provider => new ListSdkRepositoriesUseCase(provider.GetRequiredService<IUserAuthorization>(),
            new SdkRepositoriesWithoutDeleted(provider.GetRequiredService<ISdkRepositoriesGateway>(), provider.GetRequiredService<IDeletedApis>())));
        // The tab alone reads the states kept for a few minutes; the commands and the regeneration ask the forge.
        services.TryAddSingleton(provider => new ReadApiSdkRepositoriesUseCase(
            provider.GetRequiredService<ISdkRepositoriesGateway>(), provider.GetRequiredService<ISdkApiSightingsGateway>(), provider.GetRequiredService<IUserAuthorization>(),
            provider.GetRequiredService<KeptSdkRepositoryStates>(), provider.GetRequiredService<ISdkInitialisationSources>()));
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
        services.TryAddSingleton<ISdkRegenerationsGateway>(provider => new ForgeSdkRegenerations(SdkContractForgesOf(provider)));
        services.TryAddSingleton<ISdkRepositoryIdentitiesGateway>(provider => new SdkRepositoriesOfOwnedApis(new SdkRepositoriesNotRevoked(
            new ForgeSdkRepositoryIdentities(provider.GetRequiredService<ISdkRepositoriesGateway>(), SdkContractForgesOf(provider)),
            provider.GetRequiredService<ISdkRepositoriesGateway>(), provider.GetRequiredService<ISdkPipelineRevocations>()),
            new UnownedOrDeletedApis(provider.GetRequiredService<IUnownedApis>(), provider.GetRequiredService<IDeletedApis>())));
        services.AddRevokedSdkPipelines(configuration);
        services.TryAddSingleton<ISdkPipelineRevocations>(provider => new AccessSdkPipelineRevocations(provider.GetRequiredService<IRevokedSdkPipelines>()));
        services.TryAddSingleton<ISdkLinks, SdkLinks>();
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

    private static IReadOnlyDictionary<Forge, ISdkContractForge> SdkContractForgesOf(IServiceProvider provider) =>
        ForgesModule.SdkContractForgesOf(provider.GetRequiredService<GitHubAccess>(), provider.GetRequiredService<AzureDevOpsAccess>());

    private static ForgeSdkContractOrigins OriginsOf(IServiceProvider provider) => new(
        SdkContractForgesOf(provider),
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
    /// The plan of a client for <c>foundry client generate</c>: this Kiota, the contract asked of this
    /// instance, its operations read by the published reader of Contract governance, the lock of Kiota read in the
    /// repository at <paramref name="repository"/>.
    /// </summary>
    public static PlanApiClientUseCase Planning(FoundryInstance foundry, IClientGeneratorGateway kiota, string repository) =>
        Planning(new PortalClientContracts(foundry, new ContractOperationsDescriptions(new YamlContractDescriptions())), kiota, repository);

    /// <summary>
    /// The same plan for <c>foundry client generate --contract</c>, from the text of a contract the person holds, no Foundry
    /// instance being asked; with the name that contract gives its API.
    /// </summary>
    public static (PlanApiClientUseCase Planning, ApiName Name) PlanningHeld(string contract, IClientGeneratorGateway kiota, string repository)
    {
        var held = new HeldClientContract(new ContractIdentities(new YamlContractShapes()), contract);
        return (Planning(held, kiota, repository), held.Name);
    }

    /// <summary>Whether <see cref="DownloadContractAsync"/> reads a contract at this address.</summary>
    public static bool IsContractAddress(Uri address) => ContractDownload.Accepts(address);

    /// <summary>The text of the contract published at this address, read without signing in (<see cref="ContractDownload"/>), for <see cref="PlanningHeld"/>.</summary>
    public static async Task<string> DownloadContractAsync(Uri address, CancellationToken cancellationToken)
    {
        using var download = new ContractDownload(ContractDownload.Patience);
        return await download.ReadAsync(address, cancellationToken);
    }

    private static PlanApiClientUseCase Planning(IClientContractsGateway contracts, IClientGeneratorGateway kiota, string repository) =>
        new(new PinnedKiota(), kiota, contracts, new KiotaLockFiles(repository), new GoModFile(repository));

    /// <summary>The first place of <paramref name="path"/>, from <paramref name="repository"/>, that is a link, even one to nothing: a file would be written where it leads.</summary>
    public static string? LinkIn(string repository, string path) => KiotaClients.LinkIn(repository, path);

    /// <summary>Has this Kiota write the client of the plan in the repository at <paramref name="repository"/>.</summary>
    public static Task GenerateAsync(ApiClientPlanViewModel plan, IClientGeneratorGateway kiota, string repository, CancellationToken cancellationToken) =>
        new KiotaClients(kiota).GenerateAsync(plan, repository, cancellationToken);

    /// <summary>The same with the binary of Kiota in this PATH: the server's.</summary>
    internal static Task GenerateAsync(ApiClientPlanViewModel plan, string? path, string repository, CancellationToken cancellationToken) =>
        GenerateAsync(plan, new KiotaOnPath(path), repository, cancellationToken);

    /// <summary>
    /// What is to regenerate in the SDK repository of this working copy, its folder and that of the files of the pull request still
    /// open (<see cref="SdkWorkingCopy"/>), for <c>foundry client generate --project</c>
    /// (EP-007): the contract Foundry imported asked of this instance, this Kiota, the changes since the contract
    /// the repository holds classified here, by the classifier of Contract governance the portal uses.
    /// </summary>
    public static PlanSdkRegenerationUseCase PlanningProject(FoundryInstance foundry, IClientGeneratorGateway kiota, string? path, (string Repository, string? Proposed) copy) =>
        new(new SdkCheckoutFolder(copy.Repository), new PortalSdkContracts(foundry, PointedAt), KiotaOf(copy.Repository, kiota, path), ReleasesOf(new SdkWorkingCopy(copy.Repository, copy.Proposed)));

    /// <summary>This Kiota when the SDK repository pins its version, else the one of this PATH.</summary>
    private static KiotaOfSdkRepository KiotaOf(string repository, IClientGeneratorGateway kiota, string? path) =>
        new(kiota, new KiotaOnPath(path), new SdkCheckoutFolder(repository));

    /// <summary>The version of the SDK of this working copy, and the changes of its contract.</summary>
    internal static ISdkReleasesGateway ReleasesOf(SdkWorkingCopy copy) =>
        new SdkReleaseFolder(copy, new ContractCompatibilities(new YamlContractShapes()), new ContractOperationsDescriptions(new YamlContractDescriptions()));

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

    /// <summary>
    /// Has this Kiota write the code of the SDK, then writes it, its contract, its manifest, its version and its entry of
    /// the changelog in the repository, whose guides are read on this instance; for a plan without a contract, only the version and
    /// the entry of a pull request still open are taken back.
    /// </summary>
    public static Task RegenerateAsync(SdkRegenerationPlanViewModel plan, FoundryInstance foundry, IClientGeneratorGateway kiota, string? path, (string Repository, string? Proposed) copy, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(foundry);
        return RegenerateAsync(plan, new KiotaClients(KiotaOf(copy.Repository, kiota, path)).GenerateAsync, new SdkWorkingCopy(copy.Repository, copy.Proposed), foundry.ChangesPageOf(plan.Source.Api), cancellationToken);
    }

    internal static async Task RegenerateAsync(
        SdkRegenerationPlanViewModel plan, Func<ApiClientPlanViewModel, string, CancellationToken, Task> generate, SdkWorkingCopy copy, string guides, CancellationToken cancellationToken)
    {
        var folder = new SdkCheckoutFolder(copy.Repository);
        if (plan is { Contract: { } contract, Release: { } release })
        {
            var generated = await KiotaSdkProjects.GeneratedAsync(generate, SdkProject.Of(contract.Api.Name), contract, GeneratorVersion.Of(plan.GeneratorVersion), cancellationToken);
            await folder.WriteAsync(new SdkGeneratedPlan(plan, contract, release), generated, copy.Proposed, guides, cancellationToken);
            return;
        }

        if (copy.Proposed is { } proposed)
        {
            var api = new ApiName(plan.Source.Api);
            await folder.WithdrawAsync(api, await ReleasesOf(copy).VersionsAsync(SdkProject.Of(api), plan.Source.Commit, cancellationToken), proposed, cancellationToken);
        }
    }

    /// <summary>
    /// The analysis of a migration for <c>foundry migrate</c> (FR-505): this Kiota, dotnet looked for in this PATH, the changes and
    /// the contract asked of this instance, the lock and the code read in the repository at <paramref name="repository"/>, which
    /// nothing is written in; what the published guides make of the calls is only proposed (<see cref="ApplyAsync"/>).
    /// </summary>
    public static ListTouchedCallsUseCase Migrating(FoundryInstance foundry, IClientGeneratorGateway kiota, string? path, string repository) =>
        new(new PinnedKiota(), kiota, new KiotaLockFiles(repository),
            new PortalMigrationSources(foundry, new ContractOperationsDescriptions(new YamlContractDescriptions())), new DotnetConsumerCompilations(kiota, path, repository));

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
