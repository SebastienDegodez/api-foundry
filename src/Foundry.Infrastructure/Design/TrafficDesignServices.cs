using Foundry.Application.TeamSpace;
using Foundry.Application.TeamSpace.Published;
using Foundry.Application.Shared.Proposal;
using Foundry.Application.Design;
using Foundry.Application.Design.Published;
using Foundry.Application.Proposal;
using Foundry.Application.Shared.Contract;
using Foundry.Application.Shared.ContractAudits;
using Foundry.Application.Shared.Design;
using Foundry.Application.Shared.TeamContext;
using Foundry.Application.Shared.Traffic;
using Foundry.Application.Traffic;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Infrastructure.ContractCompatibility;
using Foundry.Infrastructure.ContractCorrection;
using Foundry.Infrastructure.GeneratedDocuments;
using Foundry.Infrastructure.ContractAudits;
using Foundry.Infrastructure.HarImport;
using Foundry.Infrastructure.Messages;
using Foundry.Infrastructure.Proposals;
using Foundry.Infrastructure.Microcks;
using Foundry.Infrastructure.OpenApi;
using Foundry.Infrastructure.Proposal;
using Foundry.Infrastructure.Settings;
using Foundry.Infrastructure.Stores;
using Foundry.Infrastructure.TeamContext;
using Foundry.Infrastructure.Traffic;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// Composition of the traffic routes (EP-014-S06): the binding of the flows, the traffic candidates, the contract and the
/// workflows built from traffic, the HAR import, the field divergences and their follow-up, the path patterns and the coverage
/// of the contracts. The divergence settings are read from each team's <c>config.yaml</c> (<see cref="FileSystemTeamFolder"/>),
/// the divergence decisions kept on disk beside the proposals (<see cref="FileDivergenceDecisionJournal"/>), the services
/// Microcks holds read with its read-only service account;
/// the path decisions and the contract changes are journaled by the stores (<see cref="StoreServices"/>), the traffic mappings
/// and the first launches read from the team folder. Needs Traffic observation, the contracts, the proposals and the team space
/// composed too.
/// </summary>
public static class TrafficDesignServices
{
    /// <summary>The setting of the decisions a team space's divergence journal keeps at most (<see cref="DivergenceDecisionsBound.Standard"/> by default).</summary>
    public const string MostDivergenceDecisions = "foundry.divergences.most-decisions";

    public static IServiceCollection AddFoundryTrafficDesign(this IServiceCollection services, IConfiguration configuration)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddFoundryTeamFolder(configuration);
        AddAdapters(services, configuration);
        services.AddFoundryStores(configuration);
        AddFlows(services);
        AddDivergences(services);
        AddCounts(services, configuration);
        AddContractUpdate(services);
        AddDeliveries(services);
        return services;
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
        var decisions = ProposalServices.DecisionsDirectoryOf(configuration);
        services.TryAddSingleton<IDivergenceDecisionJournalGateway>(_ => new FileDivergenceDecisionJournal(decisions,
            reason => Console.Error.WriteLine("divergence decision skipped: " + reason)));
        // Read now, not at the first decision: a wrong setting stops the host at its start, naming the setting.
        services.TryAddSingleton(DivergenceDecisionsBoundOf(configuration));
        services.TryAddSingleton<IMicrocksServicesGateway>(provider => new MicrocksConsoleServices(
            provider.GetRequiredService<IMicrocksContractsGateway>(), FoundrySettings.Text(configuration, "foundry.microcks.console-url")));
        services.TryAddSingleton<IContractUpdateWording, MessagesContractUpdateWording>();
        services.TryAddSingleton<IGeneratedDocumentWriterGateway, YamlGeneratedDocuments>();
        services.TryAddSingleton<IContractServers, OpenApiServerHosts>();
        services.TryAddSingleton<IContractEditor, YamlContractEditor>();
        services.TryAddSingleton<IContractShapes>(_ => new YamlContractShapes());
        services.TryAddSingleton(_ => HarLimits.From(configuration));
        services.TryAddSingleton<IRecordingReaderGateway>(provider =>
        {
            var limits = provider.GetRequiredService<HarLimits>();
            return new HarRecordings(limits.MaxEntries, limits.MaxBodyCharacters);
        });
    }

    private static void AddFlows(IServiceCollection services)
    {
        // The contracts each team space reads: Microcks' and those of the repository its first launch declared.
        services.TryAddSingleton<ITeamSpaceContracts, TeamSpaceContracts>();
        services.TryAddSingleton<IDeclaredContractFiles, TeamDeclaredContractFiles>();
        services.TryAddSingleton<IOwnedApis, OwnedApis>();
        services.TryAddSingleton<ITeamContractSources, TeamContractSourcesReader>();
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
        services.TryAddSingleton<TrafficFlows>();
        services.TryAddSingleton<TrafficCandidates>();
        services.TryAddSingleton<IPathPatternSources, PathPatternSourceReader>();
        services.TryAddSingleton<BindTrafficFlowsUseCase>();
        services.TryAddSingleton<ListTrafficCandidatesUseCase>();
        services.TryAddSingleton<ITeamSpaceSettings, TeamSpaceSettings>();
        services.TryAddSingleton<IGenerationSettings, TeamGenerationSettings>();
        services.TryAddSingleton<IProposalSubmissions>(provider => new ProposalSubmissions(provider.GetRequiredService<SubmitProposalUseCase>()));
        services.TryAddSingleton<ProposeTrafficExamplesUseCase>();
        services.TryAddSingleton<ListPathPatternsUseCase>();
        services.TryAddSingleton<ConfirmPathPatternUseCase>();
        services.TryAddSingleton<CorrectPathPatternUseCase>();
        services.TryAddSingleton<ContractCoverage>();
        services.TryAddSingleton<MeasureContractCoverageUseCase>();

        // The HAR import (E2.17), scoped to the hosts the team's contracts are served at.
        services.TryAddSingleton<IDesignServedHosts, ServedHostsOfDesign>();
        services.TryAddSingleton<IApiHosts, ContractServedHosts>();
        services.TryAddSingleton<ImportHarFileUseCase>();
    }

    private static void AddDivergences(IServiceCollection services)
    {
        services.TryAddSingleton<ListFieldDivergencesUseCase>();
        services.TryAddSingleton<IFieldDivergenceSources, FieldDivergenceSourceReader>();
        services.TryAddSingleton<ListDivergenceFollowUpsUseCase>();
        services.TryAddSingleton<DecideDivergenceUseCase>();
        services.TryAddSingleton<ProposeMicrocksTestUseCase>();
        services.TryAddSingleton<IContractDepartures, RetrieveContractDeparturesUseCase>();
    }

    /// <summary>
    /// The traffic counts (FR-102, FR-103, NFR-02): counted by each replica, summed by the projector, read by the team
    /// space; the counts of each replica and their sum kept in the directory shared by the replicas.
    /// </summary>
    private static void AddCounts(IServiceCollection services, IConfiguration configuration)
    {
        var decisions = ProposalServices.DecisionsDirectoryOf(configuration);
        services.TryAddSingleton<IReplicaTrafficCountsRepository>(_ => new FileReplicaTrafficCounts(decisions));
        services.TryAddSingleton<ISummedTrafficCountsGateway>(_ => new FileSummedTrafficCounts(decisions));
        services.TryAddSingleton<CountObservedTrafficUseCase>();
        services.TryAddSingleton<SumTrafficCountsUseCase>();
        services.TryAddSingleton<ReadTrafficCountsUseCase>();
    }

    /// <summary>
    /// The update of a contract to its traffic (E2.10, E2.13): previewed, and its pull request opened and traced in the
    /// contract change journal.
    /// </summary>
    private static void AddContractUpdate(IServiceCollection services)
    {
        services.TryAddSingleton<ITeamRepositoryReads, TeamRepositoryReads>();
        services.TryAddSingleton<ClassifyCompatibilityUseCase>();
        services.TryAddSingleton<ITeamContracts, DesignTeamContracts>();
        services.TryAddSingleton<IDesignTeamContracts, TeamContractsOfDesign>();
        services.TryAddSingleton<IImportedContractTexts, DesignImportedContractTexts>();
        services.TryAddSingleton<IDesignImportedContractTexts, ImportedContractTextsOfDesign>();
        services.TryAddSingleton<UpdateContractToTrafficUseCase>();
        services.TryAddSingleton<PreviewContractUpdateUseCase>();
        services.TryAddSingleton(provider => new OpenContractUpdatePullRequestUseCase(
            provider.GetRequiredService<UpdateContractToTrafficUseCase>(), provider.GetRequiredService<ClassifyCompatibilityUseCase>(),
            provider.GetRequiredService<ITeamRepositoryReads>(), provider.GetRequiredService<IPullRequestLanguagesGateway>(),
            provider.GetRequiredService<IContractUpdateWording>(), provider.GetRequiredService<IPullRequestForgeGateway>(),
            provider.GetRequiredService<IDeliveryChecks>(),
            new ContractChangeTrace(
                provider.GetRequiredService<IContractChangeJournalGateway>(),
                provider.GetRequiredService<IDecisionClock>())));
    }

    /// <summary>The contract (E2.4) and the workflows (E3.1, §14 H9) built from traffic, previewed with the checks of E1.10.</summary>
    private static void AddDeliveries(IServiceCollection services)
    {
        services.TryAddSingleton<ConsolidateTrafficContractUseCase>();
        services.TryAddSingleton<ITrafficContractConsolidation>(provider => provider.GetRequiredService<ConsolidateTrafficContractUseCase>());
        services.TryAddSingleton<PreviewTrafficContractUseCase>();
        services.TryAddSingleton<DownloadTrafficContractUseCase>();
        services.TryAddSingleton<IWorkflowTeamInputsGateway, Foundry.Infrastructure.Design.TeamWorkflowInputs>();
        services.TryAddSingleton<IDesignTrafficWorkflows, TrafficWorkflowsOfDesign>();
        services.TryAddSingleton<ITrafficWorkflowComposition, TrafficWorkflowComposition>();
        services.TryAddSingleton<PreviewTrafficWorkflowsUseCase>();
        services.TryAddSingleton<DownloadTrafficWorkflowUseCase>();
    }
}
