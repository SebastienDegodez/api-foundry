using Foundry.Application.Catalogue.Published;
using Foundry.Application.ContractAudits;
using Foundry.Application.ContractAudits.Published;
using Foundry.Application.Design;
using Foundry.Application.Design.Published;
using Foundry.Application.Proposal;
using Foundry.Application.Shared;
using Foundry.Application.TeamSpace;
using Foundry.Application.TeamSpace.Published;
using Foundry.Application.Traffic;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Infrastructure.ApiExamples;
using Foundry.Infrastructure.ApiMetadata;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.ContractAudits;
using Foundry.Infrastructure.ContractCompatibility;
using Foundry.Infrastructure.ContractCorrection;
using Foundry.Infrastructure.Draws;
using Foundry.Infrastructure.GeneratedDocuments;
using Foundry.Infrastructure.HarImport;
using Foundry.Infrastructure.Messages;
using Foundry.Infrastructure.Microcks;
using Foundry.Infrastructure.OpenApi;
using Foundry.Infrastructure.Plugin;
using Foundry.Infrastructure.Proposal;
using Foundry.Infrastructure.Proposals;
using Foundry.Infrastructure.Stores;
using Foundry.Infrastructure.TeamContext;
using Foundry.Infrastructure.Traffic;
using Foundry.Toolkit.Addresses;
using Foundry.Toolkit.Settings;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// Composition of Test design: the input contracts (E1.1, E1.11), the scenario and workflow routes (EP-014-S03) and the traffic routes (EP-014-S06).
/// The input contracts: the OpenAPI reader, the algorithm catalogue (the core's algorithms, then the plugins the host registers as
/// <see cref="IDesignAlgorithm"/>) with each team's switches read from its folder, and Microcks' imported APIs read with the read-only service account
/// (<c>foundry.microcks.url</c>, <c>client-id</c> default <c>foundry-reader</c>, <c>client-secret-path</c>, <c>token-url</c>, <c>timeout</c> default 2 s;
/// the importers' repositories named on <c>foundry.github.url</c> and <c>foundry.azure-devops.url</c>); no Microcks address: every read of Microcks is
/// unavailable. The scenario and workflow routes: the check of one feature file, the workflows composed from Gherkin scenarios with their preview and
/// downloads, the links deduced from traffic added to the contract, the examples of an existing Arazzo, and the readers they need (the Gherkin scenarios,
/// the workflows of an Arazzo document, what a contract offers a workflow). The traffic routes: the binding of the flows, the traffic candidates, the contract and the
/// workflows built from traffic, the HAR import, the field divergences and their follow-up, the path patterns and the coverage
/// of the contracts. The divergence settings are read from each team's <c>config.yaml</c> (<see cref="FileSystemTeamFolder"/>),
/// the divergence decisions and the traffic counts kept where <see cref="StateStorageModule"/> says;
/// the path decisions and the contract changes are journaled by the stores (<see cref="StoresModule"/>), the traffic mappings
/// and the first launches read from the team folder. Needs Traffic observation, the proposals and the team space
/// composed too.
/// </summary>
public static class DesignModule
{
    /// <summary>The setting of the decisions a team space's divergence journal keeps at most (<see cref="DivergenceDecisionsBound.Standard"/> by default).</summary>
    public const string MostDivergenceDecisions = "foundry.divergences.most-decisions";

    /// <summary>The default timeout of a read of Microcks: 2 s.</summary>
    public static readonly TimeSpan StandardMicrocksTimeout = TimeSpan.FromSeconds(2);

    public static IServiceCollection AddDesignModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddTeamFolder(configuration);
        AddContracts(services, configuration);
        AddWorkflowReaders(services);
        AddAdapters(services, configuration);
        services.AddStoresModule(configuration);
        AddFlows(services);
        AddDivergences(services);
        AddCounts(services, configuration);
        AddContractUpdate(services);
        AddDeliveries(services);
        AddScenarioWorkflows(services);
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

    /// <summary>The address as an absolute http or https address with a host, or none (an option the command line checks).</summary>
    public static Uri? HttpAddressOf(string value) => HttpAddresses.Of(value);

    /// <summary>The scheme and host of an http or https address, or none when it is not one.</summary>
    public static (string Scheme, string Host)? HttpAddressPartsOf(string value) => HttpAddresses.Parts(value);

    /// <summary>Whether the Microcks at <paramref name="url"/> answers within <paramref name="timeout"/>; none when the address cannot be asked.</summary>
    public static Func<CancellationToken, Task<bool?>> MicrocksAnswersOf(string url, TimeSpan timeout) => new MicrocksHealth(url, timeout).AnswersAsync;

    /// <summary>
    /// The reads of Microcks for a host that composes by hand (the command line): none available without an <paramref name="address"/>, else
    /// the REST reads with the read-only service account (<paramref name="secretFile"/> holds its secret).
    /// </summary>
    public static IMicrocksContractsGateway MicrocksContractsOf(Uri? address, TimeSpan timeout, Uri? tokenUrl, string clientId, string? secretFile) =>
        address is null
            ? new NoMicrocks()
            : new MicrocksRestContracts(address, timeout, MicrocksServiceAccount.WithSecretFile(tokenUrl, clientId, secretFile));

    /// <summary>
    /// The reads of an example generation over the <paramref name="settings"/> of a team space, for a host that composes by hand
    /// (the command line) and holds no adapter of its own.
    /// </summary>
    public static IExampleGenerationReads ExampleGenerationReadsOf(ITeamSpaceSettings settings) =>
        new ExampleGenerationReads(new TeamGenerationSettings(settings), ContractReader(), new YamlApiExamplesWriter(), new DigestDrawSource(),
            AlgorithmCatalog.Of(new RegisteredAlgorithmDeclarations().Declared()));

    /// <summary>The writer of an API's APIMetadata file, for a host that composes by hand (#626).</summary>
    public static IApiMetadataWriterGateway ApiMetadataWriter() => new YamlApiMetadataWriter();

    /// <summary>The APIMetadata files of the API's folder <paramref name="directory"/>, read from the file system, for a host that composes by hand (#626).</summary>
    public static IApiMetadataFolderGateway ApiMetadataFolderOf(string directory) => new YamlApiMetadataFolder(directory);

    /// <summary>
    /// The folder of the API's examples file <paramref name="examplesFile"/>, for a run whose examples are merged into it: its
    /// APIMetadata files, and the examples it already delivers, which the merge leaves as they are.
    /// </summary>
    public static IApiMetadataFolderGateway ApiFolderMergedInto(string examplesFile) =>
        new YamlApiMetadataFolder(Path.GetDirectoryName(examplesFile)!) { MergedInto = examplesFile };

    /// <summary>The reader of the contracts: OpenAPI ones for every use, and AsyncAPI ones for the examples of their messages (E1.11).</summary>
    internal static IContractReaderGateway ContractReader() => new GeneratedContractReader(new OpenApiContractReader());

    private static void AddContracts(IServiceCollection services, IConfiguration configuration)
    {
        services.TryAddSingleton(ContractReader());
        services.TryAddSingleton<IMicrocksContractsGateway>(provider => ShownContractsOf(provider, configuration));
        services.TryAddSingleton<InspectContractUseCase>();
        services.TryAddSingleton<RetrieveImportedContractUseCase>();
        services.TryAddSingleton<IAlgorithmDeclarationsGateway>(provider => new RegisteredAlgorithmDeclarations(provider.GetServices<IDesignAlgorithm>()));
        services.TryAddSingleton(provider => new LoadAlgorithmCatalogUseCase(provider.GetRequiredService<IAlgorithmDeclarationsGateway>()).Handle(new LoadAlgorithmCatalogQuery()));
        services.TryAddSingleton<ITeamSpaceSettings, TeamSpaceSettings>();
        services.TryAddSingleton<IDisabledAlgorithms, TeamDisabledAlgorithms>();
        services.TryAddSingleton<ListAlgorithmsUseCase>();
    }

    /// <summary>
    /// Microcks as Foundry shows it: read with the service account, and as the person who asks when the entry point gives their token
    /// (<see cref="MicrocksPersonModule"/>); without an address, none.
    /// </summary>
    internal static IMicrocksContractsGateway ShownContractsOf(IServiceProvider provider, IConfiguration configuration)
    {
        var deletions = provider.GetRequiredService<IDeletedApis>();
        if (MicrocksUrlOf(configuration) is not { } url)
        {
            return new ContractsWithoutDeleted(new NoMicrocks(), deletions);
        }

        var repositories = new ImporterRepositories(
            new Uri(FoundrySettings.Text(configuration, "foundry.github.url") is { Length: > 0 } github ? github : "https://api.github.com"),
            new Uri(FoundrySettings.Text(configuration, "foundry.azure-devops.url") is { Length: > 0 } azure ? azure : "https://dev.azure.com"));
        var whole = ReadBy(null);
        return new ContractsWithoutDeleted(whole, provider.GetService<PersonMicrocksToken>() is { } person ? ReadBy(person) : whole, deletions);

        MicrocksRestContracts ReadBy(PersonMicrocksToken? asking) =>
            new(new MicrocksReads(new Uri(url), MicrocksTimeoutOf(configuration), MicrocksAccountOf(configuration), asking), repositories, new ConsoleImporterLog());
    }

    /// <summary>Foundry's read-only service account on Microcks (<c>foundry.microcks.token-url</c>, <c>client-id</c>, <c>client-secret-path</c>).</summary>
    internal static MicrocksServiceAccount MicrocksAccountOf(IConfiguration configuration) =>
        MicrocksServiceAccount.WithSecretFile(
            FoundrySettings.Text(configuration, "foundry.microcks.token-url") is { Length: > 0 } token ? new Uri(token) : null,
            MicrocksClientIdOf(configuration),
            FoundrySettings.Text(configuration, "foundry.microcks.client-secret-path") is { Length: > 0 } secret ? secret : null);

    /// <summary>The readers the workflow and scenario routes need, each stateless, registered only when nothing else is (a test double wins).</summary>
    private static void AddWorkflowReaders(IServiceCollection services)
    {
        services.TryAddSingleton<IScenarioReaderGateway, GherkinScenarioReader>();
        services.TryAddSingleton<IArazzoReaderGateway, YamlArazzoReader>();
        services.TryAddSingleton<IWorkflowContractsGateway, OpenApiWorkflowContracts>();
    }

    /// <summary>
    /// The scenario and workflow routes (EP-014-S03, E1.3, E3.3, E3.7, E3.8): the generated documents and the contract editor
    /// are those of the traffic routes, the observed exchanges those of the traffic observation.
    /// </summary>
    private static void AddScenarioWorkflows(IServiceCollection services)
    {
        services.TryAddSingleton<CheckScenarioFileUseCase>();
        services.TryAddSingleton<IWorkflowTeamInputsGateway, TeamWorkflowInputs>();
        services.TryAddContractOwners();
        services.TryAddSingleton<IOwnedApis>(provider => provider.GetRequiredService<IContractOwners>());
        services.TryAddSingleton<IDesignScenarioWorkflows, ScenarioWorkflowsOfDesign>();
        services.TryAddSingleton<IScenarioWorkflowComposition, ScenarioWorkflowComposition>();
        services.TryAddSingleton<PreviewScenarioWorkflowsUseCase>();
        services.TryAddSingleton<DownloadScenarioWorkflowUseCase>();
        services.TryAddSingleton<DownloadContractLinksUseCase>();
        services.TryAddSingleton<ITeamSpaceSettings, TeamSpaceSettings>();
        services.TryAddSingleton<ITeamSpaceMappings, TeamSpaceMappings>();
        services.TryAddSingleton<ITeamSpaceLinks, TeamSpaceLinks>();
        services.TryAddSingleton<ITeamSpaceTransitions, TeamSpaceTransitions>();
        services.TryAddSingleton<IGenerationSettings, TeamGenerationSettings>();
        services.TryAddSingleton<IArazzoExampleSources, ArazzoExampleSourceReader>();
        services.TryAddSingleton<GenerateArazzoExamplesUseCase>();
        services.TryAddSingleton<ReadArazzoExamplesUseCase>();
    }

    /// <summary>
    /// The divergence decisions bound the host is set to (<see cref="MostDivergenceDecisions"/>), or the standard one.
    /// Lowering it below what a journal already holds hides that journal's newer decisions and refuses every new one.
    /// </summary>
    internal static DivergenceDecisionsBound DivergenceDecisionsBoundOf(IConfiguration configuration)
    {
        if (FoundrySettings.Text(configuration, MostDivergenceDecisions)?.Trim() is not { } written)
        {
            return DivergenceDecisionsBound.Default;
        }

        return int.TryParse(written, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var most) && most >= 1
            ? new DivergenceDecisionsBound(most)
            : throw new InvalidOperationException($"{MostDivergenceDecisions} must be a whole number of 1 or more, not \"{written}\"");
    }

    private static void AddAdapters(IServiceCollection services, IConfiguration configuration)
    {
        // The divergence decisions and the traffic counts, in files or in SQLite (foundry.storage.mode).
        services.AddStateStorageModule(configuration);
        // Read now, not at the first decision: a wrong setting stops the host at its start, naming the setting.
        services.TryAddSingleton(DivergenceDecisionsBoundOf(configuration));
        services.TryAddSingleton<IMicrocksServicesGateway>(provider => new MicrocksConsoleServices(
            provider.GetRequiredService<IMicrocksContractsGateway>(), FoundrySettings.Text(configuration, "foundry.microcks.console-url")));
        services.TryAddSingleton<IContractUpdateWording, MessagesContractUpdateWording>();
        services.TryAddSingleton<IGeneratedDocumentWriterGateway, YamlGeneratedDocuments>();
        services.TryAddSingleton<IContractServers, OpenApiServerHosts>();
        services.TryAddSingleton<IContractEditor, YamlContractEditor>();
        services.TryAddSingleton<IContractShapes>(_ => ContractShapesByKind.From(configuration));
        services.TryAddSingleton<IRecordingReaderGateway>(_ =>
        {
            var limits = HarLimits.From(configuration);
            return new HarRecordings(limits.MaxEntries, limits.MaxBodyCharacters);
        });
    }

    private static void AddFlows(IServiceCollection services)
    {
        // The contracts each team space reads: Microcks' and those of the repository its first launch declared.
        services.TryAddSingleton<ITeamSpaceContracts, TeamSpaceContracts>();
        services.TryAddSingleton<IDeclaredContractFiles, TeamDeclaredContractFiles>();
        services.TryAddContractOwners();
        services.TryAddSingleton<IOwnedApis>(provider => provider.GetRequiredService<IContractOwners>());
        services.TryAddTeamContracts();
        services.TryAddSingleton<ITeamSpaceBindings, TeamSpaceBindings>();
        services.TryAddSingleton<ITeamRepositoryBindings, TeamRepositoryBindings>();
        services.TryAddSingleton<ITeamSpaceSettings, TeamSpaceSettings>();
        services.TryAddSingleton<ITeamDictionaries, TeamDictionaryFiles>();
        services.TryAddSingleton<ITeamSpaceMappings, TeamSpaceMappings>();
        services.TryAddSingleton<ITeamSpaceLinks, TeamSpaceLinks>();
        services.TryAddSingleton<ITeamSpaceTransitions, TeamSpaceTransitions>();
        services.TryAddSingleton<ITrafficMappings, TeamTrafficMappings>();

        // The exchanges Traffic observation kept, read by Test design (E2.3).
        services.TryAddSingleton<IObservedExchanges, ObservedTrafficExchanges>();

        // The window the traffic covers, read by Test design's contract coverage (E2.18).
        services.TryAddSingleton<IObservationWindows, TrafficObservationWindows>();

        // Each flow bound to its contract (E2.4), its candidates (E2.3) and the path patterns (E2.8, E2.12).
        services.TryAddSingleton<IPathPatternSources, PathPatternSourceReader>();
        services.TryAddSingleton<BindTrafficFlowsUseCase>();
        services.TryAddSingleton<ListTrafficCandidatesUseCase>();
        services.TryAddSingleton<ITeamSpaceSettings, TeamSpaceSettings>();
        services.TryAddSingleton<IGenerationSettings, TeamGenerationSettings>();
        services.TryAddSingleton<ProposeTrafficExamplesUseCase>();
        services.TryAddSingleton<ListPathPatternsUseCase>();
        services.TryAddSingleton<ConfirmPathPatternUseCase>();
        services.TryAddSingleton<CorrectPathPatternUseCase>();
        services.TryAddSingleton<IContractCoverageSources, ContractCoverageSourceReader>();
        services.TryAddSingleton<MeasureContractCoverageUseCase>();

        // The HAR import (E2.17), scoped to the hosts the team's contracts are served at.
        services.TryAddSingleton<IDesignServedHosts, ServedHostsOfDesign>();
        services.TryAddSingleton<IHarImportSources, HarImportSources>();
        services.TryAddSingleton<ImportHarFileUseCase>();
    }

    private static void AddDivergences(IServiceCollection services)
    {
        services.TryAddSingleton<ListFieldDivergencesUseCase>();
        services.TryAddSingleton<ITrafficDesignSources, TrafficDesignSourceReader>();
        services.TryAddSingleton<IGraphQlTrafficSources, GraphQlTrafficSourceReader>();
        services.TryAddSingleton<ITrafficCandidateSources, TrafficCandidateSources>();
        // One journal, one instance per process: the read port is the same instance as the gateway.
        services.TryAddSingleton<IKeptDivergenceDecisionsGateway>(provider => provider.GetRequiredService<IDivergenceDecisionJournalGateway>());
        services.TryAddSingleton<ListDivergenceFollowUpsUseCase>();
        services.TryAddSingleton<ReadDivergenceFollowUpUseCase>();
        services.TryAddSingleton<IDivergenceDecisionSources, DivergenceDecisionSources>();
        services.TryAddSingleton<DecideDivergenceUseCase>();
        services.TryAddSingleton<ProposeMicrocksTestUseCase>();
        services.TryAddSingleton<IDesignContractDepartures, ContractDeparturesOfDesign>();
    }

    /// <summary>
    /// The traffic counts (FR-102, FR-103, NFR-02): counted by each replica, summed by the projector, read by the team
    /// space; the counts of each replica and their sum kept where <see cref="StateStorageModule"/> says.
    /// </summary>
    private static void AddCounts(IServiceCollection services, IConfiguration configuration)
    {
        services.TryAddSingleton(provider => new CountObservedTrafficUseCase(
            CountedSourcesOf(provider, configuration), provider.GetRequiredService<IObservedExchanges>(),
            provider.GetRequiredService<IReplicaTrafficCountsRepository>(), provider.GetRequiredService<TimeProvider>()));
        // The deleted APIs too: one restored while Microcks does not answer is counted again.
        services.TryAddSingleton(provider => new KeepMicrocksReadingUseCase(
            ContractsWithoutDeleted.WholeOf(provider.GetRequiredService<IMicrocksContractsGateway>()), provider.GetRequiredService<IMicrocksLastReadingGateway>()));
        services.TryAddSingleton<ITeamSpaceTrafficSettings, TeamSpaceTrafficSettings>();
        services.TryAddSingleton<ITrafficRetention, TeamTrafficRetention>();
        services.TryAddSingleton<SumTrafficCountsUseCase>();
        services.TryAddSingleton<IKeptSummedTrafficCountsGateway>(provider => provider.GetRequiredService<ISummedTrafficCountsGateway>());
        services.TryAddSingleton<ReadTrafficCountsUseCase>();
    }

    /// <summary>
    /// What the traffic is counted with: the sources of every screen, without the APIs private to others as there (A5.3), but for a Microcks that does not answer, whose last reading
    /// stands for it (<see cref="MicrocksOrLastReading"/>). An instance without Microcks has none to read.
    /// </summary>
    private static TrafficDesignSourceReader CountedSourcesOf(IServiceProvider provider, IConfiguration configuration)
    {
        var shown = provider.GetRequiredService<IMicrocksContractsGateway>();
        var microcks = MicrocksUrlOf(configuration) is null ? shown : new ContractsWithoutDeleted(
            new MicrocksOrLastReading(shown, provider.GetRequiredService<IMicrocksLastReadingGateway>()), provider.GetRequiredService<IDeletedApis>());
        var owners = new OwnedApis(microcks, provider.GetRequiredService<ITeamHoldings>(), provider.GetRequiredService<IContractReaderGateway>());
        var contracts = new TeamContractSourcesReader(owners, microcks, provider.GetRequiredService<IDeclaredContractFiles>(), provider.GetRequiredService<ITeamRepositoryBindings>(),
            provider.GetRequiredService<IRepositoryContractFilesGateway>(), provider.GetRequiredService<IRepositoryContractsGateway>());
        return new TrafficDesignSourceReader(
            new TeamContractsKeepingPrivateApis(contracts, provider.GetRequiredService<ITeamSpaceApis>(), provider.GetRequiredService<IUserAuthorization>()),
            provider.GetRequiredService<IContractReaderGateway>(), microcks, provider.GetRequiredService<ITrafficMappings>(),
            provider.GetRequiredService<IObservedExchanges>(), provider.GetRequiredService<IPathDecisionJournalGateway>());
    }

    /// <summary>
    /// The update of a contract to its traffic (E2.10, E2.13): previewed, and its pull request opened and traced in the
    /// contract change journal.
    /// </summary>
    private static void AddContractUpdate(IServiceCollection services)
    {
        services.TryAddSingleton<ITeamRepositoryReads, TeamRepositoryReads>();
        services.TryAddSingleton<ITeamSpaceRepositoryReads, TeamSpaceRepositoryReads>();
        services.TryAddSingleton<IProposalRepositoryReads, ProposalRepositoryReads>();
        services.TryAddSingleton<IContractCompatibilities, ContractCompatibilities>();
        services.TryAddSingleton<ITeamContracts, DesignTeamContracts>();
        services.TryAddSingleton<IDesignTeamContracts, TeamContractsOfDesign>();
        services.TryAddSingleton<IImportedContractTexts, DesignImportedContractTexts>();
        services.TryAddSingleton<IDesignImportedContractTexts, ImportedContractTextsOfDesign>();
        services.TryAddSingleton<PreviewContractUpdateUseCase>();
        services.TryAddSingleton<IContractUpdates, ContractUpdateAnswers>();
        services.TryAddSingleton<IContractTrafficUpdates, GovernedUpdates>();
        services.TryAddSingleton<IProposedCompatibility, GovernedCompatibility>();
        services.TryAddSingleton<IContractChangeSources, ContractChangeSources>();
        services.TryAddSingleton<IOpenedContractChanges, ContractChangeOpenings>();
        services.TryAddSingleton<RetrieveOpenedContractUpdateUseCase>();
        // Scoped: its journal publishes the opening through the scoped publisher of the domain events.
        services.TryAddScoped(provider => new OpenContractUpdatePullRequestUseCase(
            provider.GetRequiredService<IContractTrafficUpdates>(), provider.GetRequiredService<IContractChangeSources>(),
            provider.GetRequiredService<IContractUpdateWording>(), provider.GetRequiredService<IPullRequestForgeGateway>(),
            provider.GetRequiredService<IContractChangeJournal>()));
        // FR-204: the evolution of a contract an agent proposed, accepted by the team that owns the API.
        services.TryAddSingleton<IContractEvolutionWording, MessagesContractEvolutionWording>();
        services.TryAddSingleton<IContractsOfTeamSpace>(provider => new RepositoryEvolvedContracts(provider.GetRequiredService<IApisOfTeamSpace>(),
            provider.GetRequiredService<IDesignTeamContracts>(), provider.GetRequiredService<ITeamSpaceContracts>(), provider.GetRequiredService<IContractIdentities>()));
        services.TryAddSingleton<IEvolutionPullRequestContent, EvolutionPullRequestContent>();
        services.TryAddScoped(provider => new AcceptContractEvolutionUseCase(
            provider.GetRequiredService<IContractEvolutionRepository>(), provider.GetRequiredService<IEvolutionPullRequestContent>(),
            provider.GetRequiredService<IContractChangeSources>(), provider.GetRequiredService<IPullRequestForgeGateway>(), provider.GetRequiredService<IContractChangeJournal>()));
    }

    /// <summary>The contract (E2.4) and the workflows (E3.1, §14 H9) built from traffic, previewed with the checks of E1.10.</summary>
    private static void AddDeliveries(IServiceCollection services)
    {
        services.TryAddSingleton<IDesignTrafficContracts, TrafficContractsOfDesign>();
        services.TryAddSingleton<PreviewTrafficContractUseCase>();
        services.TryAddSingleton<DownloadTrafficContractUseCase>();
        services.TryAddSingleton<IWorkflowTeamInputsGateway, TeamWorkflowInputs>();
        services.TryAddSingleton<IDesignTrafficWorkflows, TrafficWorkflowsOfDesign>();
        services.TryAddSingleton<ITrafficWorkflowComposition, TrafficWorkflowComposition>();
        services.TryAddSingleton<PreviewTrafficWorkflowsUseCase>();
        services.TryAddSingleton<DownloadTrafficWorkflowUseCase>();
    }
}
