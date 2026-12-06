using System.Globalization;
using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Application.Shared.Design;
using Foundry.Application.Shared.Proposal;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Archive;
using Foundry.Infrastructure.AzureDevOps;
using Foundry.Infrastructure.Checks;
using Foundry.Infrastructure.Forges;
using Foundry.Infrastructure.GitHub;
using Foundry.Infrastructure.Messages;
using Foundry.Infrastructure.Microcks;
using Foundry.Infrastructure.Pending;
using Foundry.Infrastructure.Proposal;
using Foundry.Infrastructure.Rejections;
using Foundry.Infrastructure.Settings;
using Foundry.Infrastructure.Stores;
using Foundry.Infrastructure.TeamContext;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.DependencyInjection;

namespace Foundry.Infrastructure.Proposals;

/// <summary>
/// Composition of Proposal and decision and of the generations that submit proposals (EP-014-S04), the part of Java's
/// <c>FoundryApp</c> the proposal routes need: the use cases wired to their adapters, built once (singletons, constructor
/// activation or explicit factories, no reflection). The forges (<c>foundry.github-app.*</c>, <c>foundry.azure-devops.*</c>),
/// Microcks (<c>foundry.microcks.*</c>) and the team bindings (<c>foundry.*.team-bindings</c>) are read here, a bad setting
/// stopping the start. Proposals, the decision journal and the automatic merges are kept in the replica's memory; the contract changes journal, the
/// path decisions journal and the audits are files (<see cref="StoreServices"/>). Every
/// adapter not ported yet is a <c>Pending…</c> one of <see cref="Pending"/>, which fails closed; each is swapped here when its
/// story lands (the contract reader, examples writer and draws of EP-015 among them).
/// </summary>
public static class ProposalServices
{
    public static IServiceCollection AddFoundryProposals(this IServiceCollection services, IConfiguration configuration)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddFoundryStores(configuration);
        AddAdapters(services, configuration);
        AddTeamContext(services);
        AddDelivery(services, configuration);
        AddReview(services);
        AddGeneration(services);
        return services;
    }

    private static void AddAdapters(IServiceCollection services, IConfiguration configuration)
    {
        services.TryAddSingleton<InMemoryProposalStore>();
        services.TryAddSingleton<IProposalRepository>(provider => provider.GetRequiredService<InMemoryProposalStore>());
        services.TryAddSingleton<IUnitOfWork>(provider => provider.GetRequiredService<InMemoryProposalStore>());
        services.TryAddSingleton<IDecisionJournalGateway, InMemoryDecisionJournal>();
        services.TryAddSingleton<IDecisionClock, SystemDecisionClock>();
        services.TryAddSingleton<IArchiveWriterGateway, ZipArchiveWriter>();
        services.TryAddSingleton<IAutomaticMerges, InMemoryAutomaticMerges>();
        services.TryAddSingleton<IPullRequestWording, MessagesPullRequestWording>();
        services.TryAddSingleton<IPullRequestLanguagesGateway, TeamFolderPullRequestLanguages>();
        services.TryAddSingleton(_ => ConfiguredTeamBindings.Of(
            FoundrySettings.Text(configuration, "foundry.github.team-bindings"),
            FoundrySettings.Text(configuration, "foundry.azure-devops.team-bindings")));
        services.TryAddSingleton<ITeamBindings>(provider => provider.GetRequiredService<ConfiguredTeamBindings>());
        services.TryAddSingleton<IInstanceBindings>(provider => provider.GetRequiredService<ConfiguredTeamBindings>());
        services.TryAddSingleton(_ => GitHubOf(configuration));
        services.TryAddSingleton(_ => AzureDevOpsOf(configuration));
        services.TryAddSingleton(provider => ForgeRoutesOf(provider.GetRequiredService<GitHubAccess>(), provider.GetRequiredService<AzureDevOpsAccess>()));
        services.TryAddSingleton<IRepositoryContractsGateway>(provider => provider.GetRequiredService<ForgeRoutes>());
        services.TryAddSingleton<IPullRequestForgeGateway>(provider => provider.GetRequiredService<ForgeRoutes>());
        services.TryAddSingleton<IPullRequestMergesGateway>(provider => new ForgeMergeRoutes(new Dictionary<Forge, IPullRequestMergesGateway>
        {
            [Forge.GitHub] = provider.GetRequiredService<GitHubAccess>().Merges,
            [Forge.AzureDevOps] = provider.GetRequiredService<AzureDevOpsAccess>().Merges,
        }));
        services.TryAddSingleton(_ => MicrocksOf(configuration));

        // Not ported yet: fail closed until their stories land.
        services.TryAddSingleton<IContractReaderGateway, PendingContractReader>();
        services.TryAddSingleton<IWorkflowContractsGateway, PendingWorkflowContracts>();
        services.TryAddSingleton<IDeliveryChecks, ParsedDeliveryChecks>();
        services.TryAddSingleton<PendingYamlEditing>();
        services.TryAddSingleton<IRejectionFilter, YamlRejectionFilter>();
        services.TryAddSingleton<IExampleCorrector>(provider => provider.GetRequiredService<PendingYamlEditing>());
        services.TryAddSingleton<IValueConformance>(provider => provider.GetRequiredService<PendingYamlEditing>());
        services.TryAddSingleton<PendingGeneration>();
        services.TryAddSingleton<IApiExamplesWriterGateway>(provider => provider.GetRequiredService<PendingGeneration>());
        services.TryAddSingleton<IDrawSource>(provider => provider.GetRequiredService<PendingGeneration>());
        services.TryAddSingleton<IScenarioReaderGateway>(provider => provider.GetRequiredService<PendingGeneration>());
        services.TryAddSingleton<EmptyTeamFolder>();
        services.TryAddSingleton<ITeamFolderGateway>(provider => provider.GetRequiredService<EmptyTeamFolder>());
        services.TryAddSingleton<ITeamMappingsGateway>(provider => provider.GetRequiredService<EmptyTeamFolder>());
        services.TryAddSingleton<ITeamRepositoriesGateway>(provider => provider.GetRequiredService<EmptyTeamFolder>());
        services.TryAddSingleton<ITeamLinkFilesGateway>(provider => provider.GetRequiredService<EmptyTeamFolder>());
        services.TryAddSingleton<ITeamTransitionFilesGateway>(provider => provider.GetRequiredService<EmptyTeamFolder>());

        // The team folder's settings are not read yet (EP-015): no automatic acceptance, no threshold, deny by default.
        services.TryAddSingleton(ITeamAcceptanceRules.Denied);
        services.TryAddSingleton(IConfidenceThresholds.Unset);
    }

    private static void AddTeamContext(IServiceCollection services)
    {
        services.TryAddSingleton<IdentifyRepositoryOwnerUseCase>();
        services.TryAddSingleton<RepositoryAccess>();
        services.TryAddSingleton<ApiOwnership>();
        services.TryAddSingleton<ApiChangeRights>();
        services.TryAddSingleton<RetrieveGenerationSettingsUseCase>();
        services.TryAddSingleton<RetrieveGherkinMappingsUseCase>();
        services.TryAddSingleton<RetrieveTeamLinksUseCase>();
        services.TryAddSingleton<RetrieveTeamTransitionsUseCase>();
        services.TryAddSingleton<RetrieveDisabledAlgorithmsUseCase>();
        services.TryAddSingleton<RetrieveImportedContractUseCase>();
        services.TryAddSingleton<RetrieveChangeableImportedContractUseCase>();
        services.TryAddSingleton<RetrieveRepositoryContractUseCase>();
    }

    private static void AddDelivery(IServiceCollection services, IConfiguration configuration)
    {
        services.TryAddSingleton(_ => new ReviewPage(new Uri(FoundrySettings.Text(configuration, "foundry.review-page.url") is { Length: > 0 } page ? page : "http://localhost:8080/")));
        services.TryAddSingleton(provider => new PullRequestDescriptions(
            provider.GetRequiredService<IPullRequestLanguagesGateway>(), provider.GetRequiredService<IPullRequestWording>(), provider.GetRequiredService<ReviewPage>()));
        services.TryAddSingleton<DeliveryGate>();
        services.TryAddSingleton<ProposalLocks>();
        services.TryAddSingleton<MergeEligibility>();
        services.TryAddSingleton(provider => new MergeAutomaticallyUseCase(
            provider.GetRequiredService<IProposalRepository>(), provider.GetRequiredService<IAutomaticMerges>(), provider.GetRequiredService<MergeEligibility>(),
            provider.GetRequiredService<IPullRequestMergesGateway>(), provider.GetRequiredService<IDecisionJournalGateway>(), provider.GetRequiredService<IDecisionClock>(),
            provider.GetRequiredService<ProposalLocks>(), MergeAutomaticallyUseCase.DefaultMaximumAge));
        services.TryAddSingleton(provider => new OpenPullRequestUseCase(
            provider.GetRequiredService<IProposalRepository>(), provider.GetRequiredService<IUnitOfWork>(), provider.GetRequiredService<DeliveryGate>(),
            provider.GetRequiredService<IPullRequestForgeGateway>(), provider.GetRequiredService<RepositoryAccess>(), provider.GetRequiredService<IdentifyRepositoryOwnerUseCase>(),
            provider.GetRequiredService<MergeAutomaticallyUseCase>().Schedule,
            new PullRequestTrace(provider.GetRequiredService<IDecisionJournalGateway>(), provider.GetRequiredService<IDecisionClock>())));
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
            provider.GetRequiredService<IProposalRepository>(), provider.GetRequiredService<ITeamAcceptanceRules>()));
        services.TryAddSingleton(provider => new SummarizeOpenProposalsUseCase(
            provider.GetRequiredService<IProposalRepository>(), provider.GetRequiredService<IConfidenceThresholds>()));
        services.TryAddSingleton<AcceptItemUseCase>();
        services.TryAddSingleton<RejectItemUseCase>();
        services.TryAddSingleton(provider => new CorrectItemUseCase(
            provider.GetRequiredService<IProposalRepository>(), provider.GetRequiredService<IUnitOfWork>(), provider.GetRequiredService<IDecisionJournalGateway>(),
            provider.GetRequiredService<IDecisionClock>(), new ExampleEditing(provider.GetRequiredService<IValueConformance>(), provider.GetRequiredService<IExampleCorrector>())));
        services.TryAddSingleton(provider => new CancelAutomaticAcceptanceUseCase(
            provider.GetRequiredService<IProposalRepository>(), provider.GetRequiredService<IUnitOfWork>(), provider.GetRequiredService<IDecisionJournalGateway>(),
            provider.GetRequiredService<IDecisionClock>(), provider.GetRequiredService<IRejectionFilter>(), provider.GetRequiredService<ProposalLocks>()));
        services.TryAddSingleton<ListDecisionsUseCase>();
        services.TryAddSingleton<ListContractChangesUseCase>();
        services.TryAddSingleton<RetrieveSourceContractUseCase>();
        services.TryAddSingleton<ReportOperationCoverageUseCase>();
        services.TryAddSingleton<ReportScenarioTracesUseCase>();
        services.TryAddSingleton<ReportTransitionCoverageUseCase>();
    }

    private static void AddGeneration(IServiceCollection services)
    {
        services.TryAddSingleton(provider => new AcceptAutomaticallyUseCase(
            provider.GetRequiredService<IProposalRepository>(), provider.GetRequiredService<IUnitOfWork>(), provider.GetRequiredService<IDecisionJournalGateway>(),
            provider.GetRequiredService<IDecisionClock>(), provider.GetRequiredService<DeliveryGate>(), provider.GetRequiredService<ITeamAcceptanceRules>()));
        services.TryAddSingleton(provider => new SubmitProposalUseCase(
            provider.GetRequiredService<IUnitOfWork>(), provider.GetRequiredService<AcceptAutomaticallyUseCase>().Handle, ISubmissionLog.Silent));
        services.TryAddSingleton(_ => AlgorithmCatalog.Of([]));
        services.TryAddSingleton(provider => new GenerateExamplesUseCase(
            provider.GetRequiredService<RetrieveGenerationSettingsUseCase>(), provider.GetRequiredService<IContractReaderGateway>(),
            provider.GetRequiredService<IApiExamplesWriterGateway>(), provider.GetRequiredService<SubmitProposalUseCase>(),
            provider.GetRequiredService<AlgorithmCatalog>(), provider.GetRequiredService<IDrawSource>()));
        services.TryAddSingleton<ScenarioLinks>();
        services.TryAddSingleton<GenerateExamplesFromScenariosUseCase>();
        services.TryAddSingleton<ProposeContractExamplesUseCase>();
        services.TryAddSingleton<ProposeScenarioExamplesUseCase>();
        services.TryAddSingleton<ProposeRepositoryContractExamplesUseCase>();
        services.TryAddSingleton<ProposeImportedApiExamplesUseCase>();
        services.TryAddSingleton<TraceScenariosUseCase>();
        services.TryAddSingleton<InspectContractUseCase>();
    }

    private static GitHubAccess GitHubOf(IConfiguration configuration)
    {
        if (FoundrySettings.Text(configuration, "foundry.github-app.id") is not { Length: > 0 } appId)
        {
            return GitHubAccess.None();
        }

        var key = FoundrySettings.Text(configuration, "foundry.github-app.private-key-path") is { Length: > 0 } path
            ? GitHubAppKey.FromFile(appId, path)
            : throw new InvalidOperationException("foundry.github-app.private-key-path is required with foundry.github-app.id");
        return GitHubAccess.Of(Address(configuration, "foundry.github.url", "https://api.github.com"), Timeout(configuration, "foundry.github.timeout", "5s"), key);
    }

    private static AzureDevOpsAccess AzureDevOpsOf(IConfiguration configuration) =>
        FoundrySettings.Text(configuration, "foundry.azure-devops.token-path") is { Length: > 0 } tokenPath
            ? AzureDevOpsAccess.Of(Address(configuration, "foundry.azure-devops.url", "https://dev.azure.com"), Timeout(configuration, "foundry.azure-devops.timeout", "5s"),
                AzureDevOpsToken.FromFile(tokenPath, FoundrySettings.Text(configuration, "foundry.azure-devops.token-kind") ?? "pat"))
            : AzureDevOpsAccess.None();

    private static ForgeRoutes ForgeRoutesOf(GitHubAccess gitHub, AzureDevOpsAccess azureDevOps) => new(
        new Dictionary<Forge, IRepositoryContractsGateway> { [Forge.GitHub] = gitHub.Contracts, [Forge.AzureDevOps] = azureDevOps.Contracts },
        new Dictionary<Forge, IPullRequestForgeGateway> { [Forge.GitHub] = gitHub.PullRequests, [Forge.AzureDevOps] = azureDevOps.PullRequests },
        new Dictionary<Forge, IRepositoryContractFilesGateway> { [Forge.GitHub] = gitHub.Files, [Forge.AzureDevOps] = azureDevOps.Files });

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
        return new MicrocksRestContracts(new Uri(url), Timeout(configuration, "foundry.microcks.timeout", "2s"), account,
            new ImporterRepositories(Address(configuration, "foundry.github.url", "https://api.github.com"), Address(configuration, "foundry.azure-devops.url", "https://dev.azure.com")),
            new ConsoleImporterLog());
    }

    private static Uri Address(IConfiguration configuration, string name, string standard) =>
        new(FoundrySettings.Text(configuration, name) is { Length: > 0 } address ? address : standard);

    /// <summary>A duration as Quarkus writes it: <c>500ms</c>, <c>5s</c>, <c>2m</c>, or ISO-8601 (<c>PT5S</c>).</summary>
    internal static TimeSpan Timeout(IConfiguration configuration, string name, string standard)
    {
        var text = (FoundrySettings.Text(configuration, name) is { Length: > 0 } value ? value : standard).Trim();
        if (text.StartsWith("PT", StringComparison.OrdinalIgnoreCase))
        {
            return System.Xml.XmlConvert.ToTimeSpan(text);
        }

        var (number, unit) = text.EndsWith("ms", StringComparison.Ordinal) ? (text[..^2], "ms") : (text.TrimEnd('s', 'm', 'h'), text[^1..]);
        var amount = double.Parse(number, NumberStyles.Float, CultureInfo.InvariantCulture);
        return unit switch
        {
            "ms" => TimeSpan.FromMilliseconds(amount),
            "m" => TimeSpan.FromMinutes(amount),
            "h" => TimeSpan.FromHours(amount),
            _ => TimeSpan.FromSeconds(amount),
        };
    }
}
