using Foundry.Application.ContractAudits;
using Foundry.Application.ContractAudits.Published;
using Foundry.Application.TeamSpace;
using Foundry.Application.TeamSpace.Published;
using Foundry.Application.Proposal;
using Foundry.Application.Design;
using Foundry.Application.Design.Published;
using Foundry.Application.Shared.TeamContext;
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
/// the divergence decisions and the traffic counts kept where <see cref="StateStorage"/> says, the services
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
        AddCounts(services);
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
        // The divergence decisions and the traffic counts, in files or in SQLite (foundry.storage.mode).
        services.AddFoundryStateStorage(configuration);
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
        services.TryAddSingleton<IApiHosts, ContractServedHosts>();
        services.TryAddSingleton<ImportHarFileUseCase>();
    }

    private static void AddDivergences(IServiceCollection services)
    {
        services.TryAddSingleton<ListFieldDivergencesUseCase>();
        services.TryAddSingleton<ITrafficDesignSources, TrafficDesignSourceReader>();
        // One journal, one instance per process: the read port is the same instance as the gateway.
        services.TryAddSingleton<IKeptDivergenceDecisionsGateway>(provider => provider.GetRequiredService<IDivergenceDecisionJournalGateway>());
        services.TryAddSingleton<ListDivergenceFollowUpsUseCase>();
        services.TryAddSingleton<ReadDivergenceFollowUpUseCase>();
        services.TryAddSingleton<DecideDivergenceUseCase>();
        services.TryAddSingleton<ProposeMicrocksTestUseCase>();
        services.TryAddSingleton<IDesignContractDepartures, ContractDeparturesOfDesign>();
    }

    /// <summary>
    /// The traffic counts (FR-102, FR-103, NFR-02): counted by each replica, summed by the projector, read by the team
    /// space; the counts of each replica and their sum kept where <see cref="StateStorage"/> says.
    /// </summary>
    private static void AddCounts(IServiceCollection services)
    {
        services.TryAddSingleton<CountObservedTrafficUseCase>();
        services.TryAddSingleton<ITeamSpaceTrafficSettings, TeamSpaceTrafficSettings>();
        services.TryAddSingleton<ITrafficRetention, TeamTrafficRetention>();
        services.TryAddSingleton<SumTrafficCountsUseCase>();
        services.TryAddSingleton<IKeptSummedTrafficCountsGateway>(provider => provider.GetRequiredService<ISummedTrafficCountsGateway>());
        services.TryAddSingleton<ReadTrafficCountsUseCase>();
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
        services.TryAddSingleton(provider => new OpenContractUpdatePullRequestUseCase(
            provider.GetRequiredService<IContractTrafficUpdates>(), provider.GetRequiredService<IContractChangeSources>(),
            provider.GetRequiredService<IContractUpdateWording>(), provider.GetRequiredService<IPullRequestForgeGateway>(),
            provider.GetRequiredService<IContractChangeJournal>()));
    }

    /// <summary>The contract (E2.4) and the workflows (E3.1, §14 H9) built from traffic, previewed with the checks of E1.10.</summary>
    private static void AddDeliveries(IServiceCollection services)
    {
        services.TryAddSingleton<IDesignTrafficContracts, TrafficContractsOfDesign>();
        services.TryAddSingleton<PreviewTrafficContractUseCase>();
        services.TryAddSingleton<DownloadTrafficContractUseCase>();
        services.TryAddSingleton<IWorkflowTeamInputsGateway, Foundry.Infrastructure.Design.TeamWorkflowInputs>();
        services.TryAddSingleton<IDesignTrafficWorkflows, TrafficWorkflowsOfDesign>();
        services.TryAddSingleton<ITrafficWorkflowComposition, TrafficWorkflowComposition>();
        services.TryAddSingleton<PreviewTrafficWorkflowsUseCase>();
        services.TryAddSingleton<DownloadTrafficWorkflowUseCase>();
    }
}
