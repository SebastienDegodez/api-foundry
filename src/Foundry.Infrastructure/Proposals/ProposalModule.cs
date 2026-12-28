using Foundry.Infrastructure.ImportedApis;
using Foundry.Application.Catalogue.Published;
using Foundry.Application.Shared;
using Foundry.Application.Design.Published;
using Foundry.Application.TeamSpace;
using Foundry.Application.TeamSpace.Published;
using System.Globalization;
using Foundry.Application.Design;
using Foundry.Application.ImportedApis;
using Foundry.Application.PipelineGeneration;
using Foundry.Application.Proposal;
using Foundry.Application.Proposal.Published;
using Foundry.Domain.Catalogue;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ApiExamples;
using Foundry.Infrastructure.ApiMetadata;
using Foundry.Infrastructure.Archive;
using Foundry.Infrastructure.AzureDevOps;
using Foundry.Infrastructure.Checks;
using Foundry.Infrastructure.Design;
using Foundry.Infrastructure.Draws;
using Foundry.Infrastructure.ExampleCorrection;
using Foundry.Infrastructure.Forges;
using Foundry.Infrastructure.GitHub;
using Foundry.Infrastructure.Messages;
using Foundry.Infrastructure.Microcks;
using Foundry.Infrastructure.OpenApi;
using Foundry.Infrastructure.Proposal;
using Foundry.Infrastructure.Rejections;
using Foundry.Infrastructure.Settings;
using Foundry.Infrastructure.Stores;
using Foundry.Infrastructure.TeamContext;
using Foundry.SharedKernel.Events;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.DependencyInjection;

namespace Foundry.Infrastructure.Proposals;

/// <summary>
/// Composition of Proposal and decision and of the generations that submit proposals (EP-014-S04), what the proposal routes need: the use cases
/// wired to their adapters, built once (singletons, constructor activation or explicit factories, no reflection). The forges
/// (<c>foundry.github-app.*</c>, <c>foundry.azure-devops.*</c>), Microcks (<c>foundry.microcks.*</c>) and the team bindings
/// (<c>foundry.*.team-bindings</c>) are read here, a bad setting stopping the start. The proposals, the decision journal and the proposed contracts are kept where
/// <see cref="StateStorageModule"/> says, the automatic merges with them; the contract changes journal, the path decisions journal and the audits are files (<see cref="StoresModule"/>).
/// Every adapter not built yet is a <c>Pending…</c> one, which fails closed; each is swapped here when its story lands
/// (the Gherkin reader and the workflow contracts among them).
/// </summary>
public static class ProposalModule
{
    /// <summary>The journals whose opened pull requests are followed: those of the team spaces that are not archived (A2.2).</summary>
    public static IDeliveredExamplesJournalGateway FollowedDeliveriesOf(IServiceProvider services) =>
        new DeliveriesOfOpenSpaces(services.GetRequiredService<IDeliveredExamplesJournalGateway>(), services.GetRequiredService<IArchivedSpaces>());

    public static IServiceCollection AddProposalModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddStoresModule(configuration);
        AddAdapters(services, configuration);
        AddMicrocksReading(services, configuration);
        AddTeamContext(services);
        AddDelivery(services, configuration);
        AddReview(services);
        AddGeneration(services);
        return services;
    }

    /// <summary>
    /// The proposals of one run of the command line, kept in memory, as the two ports the use cases take: the repository the
    /// proposal is read from and the unit of work it is committed through (one instance, so a committed proposal is found).
    /// </summary>
    public static (IProposalRepository Proposals, IUnitOfWork UnitOfWork) InMemoryProposals()
    {
        var store = new InMemoryProposalStore();
        return (store, store);
    }

    /// <summary>
    /// The sources of the delivery (the checks, the text of the pull request in the language of the team space and the review page),
    /// for a host that composes by hand (the command line) and holds no adapter of its own.
    /// </summary>
    public static IDeliverySources DeliverySourcesOf(ITeamSpaceSettings settings, IPullRequestWording wording, ReviewPage reviewPage) =>
        new DeliverySources(new YamlRejectionFilter(), new ParsedDeliveryChecks(), PullRequestLanguagesOf(settings), wording, reviewPage);

    /// <summary>The archive writer of the exports (a ZIP), for a host that composes by hand.</summary>
    public static IArchiveWriterGateway ArchiveWriter() => new ZipArchiveWriter();

    /// <summary>The files of the folder of an API's examples file, read from the file system, for a host that composes by hand (#624).</summary>
    public static IApiExamplesFolderGateway ApiExamplesFolder() => new FileSystemApiExamplesFolder();

    /// <summary>The reading of APIExamples texts and their merge as text, for a host that composes by hand (#624).</summary>
    public static IApiExamplesText ApiExamplesText() => new YamlApiExamplesText();

    /// <summary>The reading of APIMetadata texts and their merge as text, for a host that composes by hand (#626).</summary>
    public static IApiMetadataText ApiMetadataText() => new YamlApiMetadataText();

    /// <summary>The pull request languages of the team spaces whose settings are <paramref name="settings"/>, for a host that composes by hand.</summary>
    internal static IPullRequestLanguagesGateway PullRequestLanguagesOf(ITeamSpaceSettings settings) => new TeamFolderPullRequestLanguages(settings);

    private static void AddAdapters(IServiceCollection services, IConfiguration configuration)
    {
        // The proposals, the contracts proposed from traffic and the decision journal, in files or in SQLite (foundry.storage.mode).
        services.AddStateStorageModule(configuration);
        services.TryAddSingleton<IUnitOfWork, RepositoryUnitOfWork>();
        services.TryAddSingleton<IProposedApis, ProposedApiList>();
        services.TryAddSingleton<IMergedExamples, MergedExampleList>();
        services.TryAddSingleton<IDecisionClock, SystemDecisionClock>();
        services.TryAddSingleton<IArchiveWriterGateway, ZipArchiveWriter>();
        services.TryAddSingleton<IPullRequestWording, MessagesPullRequestWording>();
        services.TryAddSingleton<IPullRequestLanguagesGateway, TeamFolderPullRequestLanguages>();
        services.AddTeamBindings(configuration);
        services.AddForgesModule(configuration);
        services.TryAddSingleton<IPullRequestMergesGateway>(provider => new ForgeMergeRoutes(new Dictionary<Forge, IPullRequestMergesGateway>
        {
            [Forge.GitHub] = provider.GetRequiredService<GitHubAccess>().Merges,
            [Forge.AzureDevOps] = provider.GetRequiredService<AzureDevOpsAccess>().Merges,
        }));
        services.TryAddSingleton<IMicrocksContractsGateway>(provider => new ContractsWithoutDeleted(MicrocksOf(configuration), provider.GetRequiredService<IDeletedApis>()));
        services.TryAddSingleton<IContractReaderGateway, OpenApiContractReader>();
        // The APIExamples file and the seeded draws, as the command line writes and draws them.
        services.TryAddSingleton<IApiExamplesWriterGateway, YamlApiExamplesWriter>();
        services.TryAddSingleton<IDrawSource, DigestDrawSource>();
        services.AddTeamFolder(configuration);
        services.TryAddSingleton<ITeamSpaceTrafficSettings, TeamSpaceTrafficSettings>();
        services.TryAddSingleton<IProposalRetention, TeamProposalRetention>();


        // The delivery checks and the editing of the proposed APIExamples files, an edited value held against the contract.
        services.TryAddSingleton<IAsyncDeliveryChecks, ParsedDeliveryChecks>();
        services.TryAddSingleton<IDeliveryChecks>(provider => provider.GetRequiredService<IAsyncDeliveryChecks>());
        services.TryAddSingleton<IRejectionFilter, YamlRejectionFilter>();
        services.TryAddSingleton<IExampleCorrector, YamlExampleCorrector>();
        services.TryAddSingleton<IValueConformance, ContractValueConformance>();
        services.TryAddSingleton<IApiExamplesWriterGateway, YamlApiExamplesWriter>();
        services.TryAddSingleton<IDrawSource, DigestDrawSource>();

        // The team's rules of its config.yaml (E4.3, E1.13): threshold, automatic acceptance and merge, read again on every question.
        services.TryAddSingleton<ITeamSpaceAutomaticRules, TeamSpaceAutomaticRules>();
        services.TryAddSingleton<TeamContextAcceptanceRules>();
        services.TryAddSingleton<ITeamAcceptanceRules>(provider => provider.GetRequiredService<TeamContextAcceptanceRules>());
        services.TryAddSingleton<IConfidenceThresholds>(provider => provider.GetRequiredService<TeamContextAcceptanceRules>());
    }

    private static void AddTeamContext(IServiceCollection services)
    {
        services.TryAddSingleton<ITeamSpaceRepositoryOwners, TeamSpaceRepositoryOwners>();
        services.TryAddSingleton<IDesignTrafficContracts, TrafficContractsOfDesign>();
        services.TryAddSingleton<ITrafficContractConsolidation, TrafficContractConsolidation>();
        services.TryAddSingleton<ITeamRepositoryReads, TeamRepositoryReads>();
        services.TryAddSingleton<ITeamSpaceRepositoryReads, TeamSpaceRepositoryReads>();
        services.TryAddSingleton<IProposalRepositoryReads, ProposalRepositoryReads>();
        services.TryAddSingleton<IDesignRepositoryReads, DesignRepositoryReads>();
        services.TryAddSingleton<IContractOwners, OwnedApis>();
        services.TryAddSingleton<IOwnedApis>(provider => provider.GetRequiredService<IContractOwners>());
        services.TryAddSingleton<IDesignContractOwners, OwnedApisOfDesign>();
        services.TryAddSingleton<IDesignOwnedApis>(provider => provider.GetRequiredService<IDesignContractOwners>());
        services.TryAddSingleton<ITeamHoldings, TeamRepositoryOwners>();
        services.TryAddSingleton<Foundry.Application.Design.IRepositoryOwners>(provider => provider.GetRequiredService<ITeamHoldings>());
        services.TryAddSingleton<Foundry.Application.Proposal.IRepositoryOwners, ProposalRepositoryOwners>();
        services.TryAddSingleton<IImportedApiOwnerships, DesignImportedApiOwnerships>();
        services.TryAddSingleton<ListImportedApisUseCase>();
        services.TryAddSingleton<ITeamSpaceSettings, TeamSpaceSettings>();
        services.TryAddSingleton<IGenerationSettings, TeamGenerationSettings>();
        services.TryAddSingleton<ITeamSpaceMappings, TeamSpaceMappings>();
        services.TryAddSingleton<IGherkinMappings, TeamGherkinMappings>();
        services.TryAddSingleton<ITeamSpaceLinks, TeamSpaceLinks>();
        services.TryAddSingleton<ITeamSpaceTransitions, TeamSpaceTransitions>();
        services.TryAddSingleton<RetrieveImportedContractUseCase>();
        services.TryAddSingleton<RetrieveOwnedImportedContractUseCase>();
        services.TryAddSingleton<RetrieveChangeableImportedContractUseCase>();
        services.TryAddSingleton<RetrieveRepositoryContractUseCase>();
    }

    private static void AddDelivery(IServiceCollection services, IConfiguration configuration)
    {
        services.TryAddSingleton(_ => new ReviewPage(new Uri(FoundrySettings.Text(configuration, "foundry.review-page.url") is { Length: > 0 } page ? page : "http://localhost:8080/")));
        services.TryAddSingleton<IDeliverySources, DeliverySources>();
        services.TryAddSingleton<ProposalLocks>(); // of this process, unless the storage mode holds them between replicas
        // Read here, before the host is built: an age that is none stops the start before any merge is given up.
        var maximumAge = AutomaticMergeAge.Of(configuration);
        services.TryAddSingleton<IMergeSources>(provider => new MergeSourcesReader(provider.GetRequiredService<ITeamAcceptanceRules>(),
            provider.GetRequiredService<IDeliverySources>(), provider.GetRequiredService<IProposalRepositoryReads>(),
            provider.GetRequiredService<Application.Proposal.IRepositoryOwners>(), provider.GetRequiredService<IUnownedApis>(), maximumAge));
        services.TryAddSingleton<IDecisionJournals>(provider => new DecisionJournals(provider.GetRequiredService<IDecisionJournalGateway>(),
            provider.GetRequiredService<IDecisionClock>(), provider.GetService<IAutomaticMergeLog>() ?? new NoAutomaticMergeLog()));
        services.TryAddSingleton<IMergesOnForge>(provider => new MergesOnForge(provider.GetRequiredService<IAutomaticMergeRepository>(),
            provider.GetRequiredService<IPullRequestMergesGateway>()));
        services.TryAddSingleton(provider => new MergeAutomaticallyUseCase(
            provider.GetRequiredService<IProposalRepository>(), provider.GetRequiredService<IMergesOnForge>(), provider.GetRequiredService<IMergeSources>(),
            provider.GetRequiredService<IDecisionJournals>(), provider.GetRequiredService<ProposalLocks>()));
        // The pinned opening of a pull request goes to the team's rule of automatic merge (E4.3), a domain event handler.
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IDomainEventHandler<ProposalPullRequestOpened>, MergeAutomaticallyUseCase>(
            provider => provider.GetRequiredService<MergeAutomaticallyUseCase>()));
        services.TryAddSingleton<IOpenPullRequestSources>(provider => new OpenPullRequestSources(provider.GetRequiredService<IProposalRepositoryReads>(),
            provider.GetRequiredService<Foundry.Application.Proposal.IRepositoryOwners>(), provider.GetRequiredService<IDeliverySources>()));
        // Scoped: the publisher of the domain events is scoped, so that its handlers resolve in the request's scope.
        services.TryAddScoped<IPullRequestJournals>(provider => new PullRequestJournals(provider.GetRequiredService<IDecisionJournalGateway>(),
            provider.GetRequiredService<IDeliveredExamplesJournalGateway>(), provider.GetRequiredService<IDecisionClock>(), new ApiExamplesStatuses(),
            provider.GetRequiredService<IDomainEventPublisher>(), new StandardErrorPullRequestLog()));
        services.TryAddScoped<OpenPullRequestUseCase>();
        services.TryAddSingleton<IOpenedPullRequestSources, OpenedPullRequestSources>();
        services.TryAddSingleton<RetrieveOpenedPullRequestUseCase>();
        services.TryAddSingleton<ApproveProposalUseCase>();
        services.TryAddSingleton<DownloadExamplesArchiveUseCase>();
        services.TryAddSingleton<PreparePullRequestDescriptionUseCase>();
        services.TryAddSingleton<EditPullRequestDescriptionUseCase>();
        services.TryAddSingleton<PreviewDeliveryUseCase>();
        services.TryAddSingleton<CheckDeliveryUseCase>();
        services.TryAddSingleton<RetrieveAutomaticMergeUseCase>();
    }

    private static void AddReview(IServiceCollection services)
    {
        services.TryAddSingleton(provider => RetrieveProposalUseCase.WithAcceptance(
            provider.GetRequiredService<IProposalRepository>(), provider.GetRequiredService<ITeamAcceptanceRules>(), provider.GetRequiredService<IUserAuthorization>()));
        services.TryAddSingleton(provider => new SummarizeOpenProposalsUseCase(
            provider.GetRequiredService<IProposalRepository>(), provider.GetRequiredService<IConfidenceThresholds>(), provider.GetRequiredService<IUserAuthorization>()));
        services.TryAddSingleton<IProposalAccess, ProposalAccess>();
        services.TryAddSingleton<AcceptItemUseCase>();
        services.TryAddSingleton<RejectItemUseCase>();
        services.TryAddSingleton<ICorrectionSources>(provider => new ProposalCorrectionSources(provider.GetRequiredService<IDecisionClock>(),
            new ExampleEditing(provider.GetRequiredService<IValueConformance>(), provider.GetRequiredService<IExampleCorrector>())));
        // Scoped: the publisher of the domain events is scoped, so that its handlers resolve in the request's scope.
        services.TryAddScoped(provider => new CorrectItemUseCase(
            provider.GetRequiredService<IProposalAccess>(), provider.GetRequiredService<IUnitOfWork>(), provider.GetRequiredService<IDecisionJournalGateway>(),
            provider.GetRequiredService<ICorrectionSources>(), provider.GetRequiredService<IDomainEventPublisher>()));
        services.TryAddSingleton(provider => new CancelAutomaticAcceptanceUseCase(
            provider.GetRequiredService<IProposalAccess>(), provider.GetRequiredService<IUnitOfWork>(), provider.GetRequiredService<IDecisionJournals>(),
            provider.GetRequiredService<IRejectionFilter>(), provider.GetRequiredService<ProposalLocks>()));
        // One journal, one instance per process: each read port is the same instance as its gateway.
        services.TryAddSingleton<IKeptDecisionsGateway>(provider => provider.GetRequiredService<IDecisionJournalGateway>());
        services.TryAddSingleton<IKeptContractChangesGateway>(provider => provider.GetRequiredService<IContractChangeJournalGateway>());
        services.TryAddSingleton<IKeptDeliveredExamplesGateway>(provider => provider.GetRequiredService<IDeliveredExamplesJournalGateway>());
        services.TryAddSingleton<ListDecisionsUseCase>();
        services.TryAddSingleton<ListContractChangesUseCase>();
        // EP-001-S12: each entry with the last reading of Microcks, stale beyond the threshold of the catalogue (one setting).
        services.TryAddSingleton(provider => new ListDeliveredExamplesUseCase(provider.GetRequiredService<IKeptDeliveredExamplesGateway>(),
            provider.GetRequiredService<IKeptMicrocksReadingsGateway>(), provider.GetRequiredService<StalenessThreshold>().Duration,
            provider.GetRequiredService<TimeProvider>(), provider.GetRequiredService<IUserAuthorization>()));
        services.TryAddSingleton<ListProposedContractsUseCase>();
        services.TryAddSingleton<RetrieveProposedContractUseCase>();
        services.TryAddSingleton<RetrieveWithdrawalUseCase>();
        services.TryAddSingleton<AcceptProposedContractUseCase>();
        services.TryAddSingleton<RejectProposedContractUseCase>();
        services.TryAddSingleton<RetrieveSourceContractUseCase>();
        services.TryAddSingleton<ReportOperationCoverageUseCase>();
        services.TryAddSingleton<ReportScenarioTracesUseCase>();
        services.TryAddSingleton<IWorkflowTeamInputsGateway, Foundry.Infrastructure.Design.TeamWorkflowInputs>();
        services.TryAddSingleton<ReportTransitionCoverageUseCase>();
    }

    private static void AddGeneration(IServiceCollection services)
    {
        services.TryAddSingleton(provider => new AcceptAutomaticallyUseCase(
            provider.GetRequiredService<IProposalRepository>(), provider.GetRequiredService<IUnitOfWork>(), provider.GetRequiredService<IDecisionJournals>(),
            provider.GetRequiredService<IDeliverySources>(), provider.GetRequiredService<ITeamAcceptanceRules>()));
        services.TryAddSingleton(provider => new SubmitProposalUseCase(
            provider.GetRequiredService<IUnitOfWork>(), provider.GetRequiredService<AcceptAutomaticallyUseCase>().HandleAsync, ISubmissionLog.Silent,
            provider.GetRequiredService<IUserAuthorization>()));
        services.TryAddSingleton(_ => AlgorithmCatalog.Of([]));
        services.TryAddSingleton<ITeamSpaceSettings, TeamSpaceSettings>();
        services.TryAddSingleton<IAiChoices, TeamAiChoices>();
        services.TryAddSingleton<ITeamSpaceSkills, TeamSpaceSkills>();
        services.TryAddSingleton<ITeamSkills, TeamSkillFiles>();
        services.TryAddSingleton<IExampleGenerationReads>(provider => new ExampleGenerationReads(
            provider.GetRequiredService<IGenerationSettings>(), provider.GetRequiredService<IContractReaderGateway>(),
            provider.GetRequiredService<IApiExamplesWriterGateway>(), provider.GetRequiredService<IDrawSource>(),
            provider.GetRequiredService<AlgorithmCatalog>()));
        services.TryAddSingleton<IExampleOwnershipReads>(provider => new ExampleOwnershipReads(
            provider.GetRequiredService<IOwnedApis>(), provider.GetRequiredService<Foundry.Application.Design.IRepositoryOwners>(),
            provider.GetRequiredService<IDesignRepositoryReads>(), provider.GetRequiredService<IRepositoryContractsGateway>(),
            provider.GetRequiredService<IMicrocksContractsGateway>()));
        services.TryAddSingleton<IScenarioLinkSources, ScenarioLinkSourcesReader>();
        services.TryAddSingleton<IScenarioExampleSources>(provider => new ExampleGenerationSourceReader(
            provider.GetRequiredService<IExampleGenerationReads>(), provider.GetRequiredService<IExampleOwnershipReads>(),
            provider.GetRequiredService<IScenarioLinkSources>()));
        services.TryAddSingleton<IExampleGenerationSources>(provider => provider.GetRequiredService<IScenarioExampleSources>());
        services.TryAddSingleton<IExampleGapFilling>(provider => ExampleGapFillings.WithAi(
            provider.GetRequiredService<IAiChoices>(), provider.GetRequiredService<IAiEngineGateway>(),
            provider.GetRequiredService<IAiUsageJournalGateway>(), provider.GetRequiredService<ITeamSkills>(),
            provider.GetRequiredService<IAiOutputsGateway>(), provider.GetRequiredService<IGapFillingLog>()));
        services.TryAddSingleton(provider => new ProposalGapAnswers(provider.GetRequiredService<TimeProvider>()));
        services.TryAddSingleton<IKeptGapAnswers>(provider => provider.GetRequiredService<ProposalGapAnswers>());
        services.TryAddSingleton<IGapAnswersOfProposal>(provider => provider.GetRequiredService<ProposalGapAnswers>());
        services.TryAddSingleton<IExampleGapAnswers, StoredAiAnswers>();
        services.TryAddSingleton<FillExampleGapsUseCase>();
        services.TryAddSingleton<ProposeContractExamplesUseCase>();
        services.TryAddSingleton<ProposeScenarioExamplesUseCase>();
        services.TryAddSingleton<ProposeRepositoryContractExamplesUseCase>();
        services.TryAddSingleton<ProposeImportedApiExamplesUseCase>();
        services.TryAddSingleton<TraceScenariosUseCase>();
        services.TryAddSingleton<InspectContractUseCase>();
    }

    /// <summary>Microcks at <c>foundry.microcks.url</c>, read with its service account; without an address, none.</summary>
    private static IMicrocksContractsGateway MicrocksOf(IConfiguration configuration)
    {
        if (FoundrySettings.Text(configuration, "foundry.microcks.url") is not { Length: > 0 } url)
        {
            return new NoMicrocks();
        }

        var tokenUrl = FoundrySettings.Text(configuration, "foundry.microcks.token-url") is { Length: > 0 } token ? new Uri(token) : null;
        var account = MicrocksServiceAccount.WithSecretFile(tokenUrl, FoundrySettings.Text(configuration, "foundry.microcks.client-id") ?? "foundry-reader",
            FoundrySettings.Text(configuration, "foundry.microcks.client-secret-path") is { Length: > 0 } secret ? secret : null);
        return new MicrocksRestContracts(new Uri(url), FoundrySettings.Duration(configuration, "foundry.microcks.timeout", "2s"), account,
            new ImporterRepositories(Address(configuration, "foundry.github.url", "https://api.github.com"), Address(configuration, "foundry.azure-devops.url", "https://dev.azure.com")),
            new ConsoleImporterLog());
    }

    private static Uri Address(IConfiguration configuration, string name, string standard) =>
        new(FoundrySettings.Text(configuration, name) is { Length: > 0 } address ? address : standard);

    /// <summary>A duration, see <see cref="FoundryDurations"/>.</summary>
    internal static TimeSpan Timeout(IConfiguration configuration, string name, string standard) =>
        FoundryDurations.Parse(FoundrySettings.Text(configuration, name) is { Length: > 0 } value ? value : standard);
    /// <summary>The folder of the proposals and decisions (<c>foundry.decisions.directory</c>, <c>decisions</c> by default).</summary>
    public static string DecisionsDirectoryOf(IConfiguration configuration) =>
        FoundrySettings.Text(configuration, "foundry.decisions.directory") is { Length: > 0 } directory ? directory : "decisions";

    /// <summary>
    /// The reading of Microcks for the delivered examples (FR-104, EP-001-S12): Microcks at <c>foundry.microcks.url</c>, read with
    /// Foundry's read-only service account (<c>foundry.microcks.token-url</c>, <c>foundry.microcks.client-id</c>,
    /// <c>foundry.microcks.client-secret-path</c>) within <c>foundry.microcks.timeout</c>, none without an address; the store of the
    /// last reading of each team space, read through the same instance by the delivered examples list and the merged examples
    /// the catalogue reads (EP-001-S13); and the use case the projection runs.
    /// </summary>
    internal static void AddMicrocksReading(IServiceCollection services, IConfiguration configuration)
    {
        services.TryAddSingleton<IMicrocksExamplesGateway>(_ => MicrocksExamplesOf(configuration));
        services.TryAddSingleton<IKeptMicrocksReadingsGateway>(provider => provider.GetRequiredService<IMicrocksReadingStoreGateway>());
        services.TryAddSingleton<ReadMicrocksExamplesUseCase>();
    }

    private static IMicrocksExamplesGateway MicrocksExamplesOf(IConfiguration configuration)
    {
        if (DesignModule.MicrocksUrlOf(configuration) is not { } url)
        {
            return new NoMicrocks();
        }

        var tokenUrl = FoundrySettings.Text(configuration, "foundry.microcks.token-url") is { Length: > 0 } token ? new Uri(token) : null;
        var account = MicrocksServiceAccount.WithSecretFile(tokenUrl, DesignModule.MicrocksClientIdOf(configuration),
            FoundrySettings.Text(configuration, "foundry.microcks.client-secret-path") is { Length: > 0 } secret ? secret : null);
        return new MicrocksRestExamples(new Uri(url), DesignModule.MicrocksTimeoutOf(configuration), account);
    }
}
