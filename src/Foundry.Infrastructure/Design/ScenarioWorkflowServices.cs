using Foundry.Application.TeamSpace;
using Foundry.Application.TeamSpace.Published;
using Foundry.Application.Shared.Proposal;
using Foundry.Application.Design;
using Foundry.Application.Design.Published;
using Foundry.Application.Proposal;
using Foundry.Application.Shared.ContractAudits;
using Foundry.Application.Shared.Design;
using Foundry.Application.Shared.TeamContext;
using Foundry.Infrastructure.Proposals;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// Composition of the scenario and workflow routes (EP-014-S03, E1.3, E3.3, E3.7, E3.8): the check of one feature file, the
/// workflows composed from Gherkin scenarios with their preview and downloads, the links deduced from traffic added to the
/// contract, and the examples of an existing Arazzo. Their adapters come from the other compositions (the workflow readers
/// and the generation of <c>AddFoundryProposals</c>, the generated documents and the contract editor of
/// <c>AddFoundryTrafficDesign</c>, the observed exchanges of the traffic observation): it runs after them.
/// </summary>
public static class ScenarioWorkflowServices
{
    public static IServiceCollection AddFoundryScenarioWorkflows(this IServiceCollection services)
    {
        services.AddFoundryWorkflowReaders();
        services.TryAddSingleton<CheckScenarioFileUseCase>();
        services.TryAddSingleton<IWorkflowTeamInputsGateway, TeamWorkflowInputs>();
        services.TryAddSingleton<ScenarioFeatureReader>();
        services.TryAddSingleton<WorkflowViewBuilder>();
        services.TryAddSingleton<IOwnedApis, OwnedApis>();
        services.TryAddSingleton<IDesignScenarioWorkflows, ScenarioWorkflowsOfDesign>();
        services.TryAddSingleton<IScenarioWorkflowComposition, ScenarioWorkflowComposition>();
        services.TryAddSingleton<ProposeContractLinksUseCase>();
        services.TryAddSingleton<PreviewScenarioWorkflowsUseCase>();
        services.TryAddSingleton<DownloadScenarioWorkflowUseCase>();
        services.TryAddSingleton<DownloadContractLinksUseCase>();
        services.TryAddSingleton<ITeamSpaceSettings, TeamSpaceSettings>();
        services.TryAddSingleton<ITeamSpaceMappings, TeamSpaceMappings>();
        services.TryAddSingleton<ITeamSpaceLinks, TeamSpaceLinks>();
        services.TryAddSingleton<ITeamSpaceTransitions, TeamSpaceTransitions>();
        services.TryAddSingleton<IGenerationSettings, TeamGenerationSettings>();
        services.TryAddSingleton<IProposalSubmissions>(provider => new ProposalSubmissions(provider.GetRequiredService<SubmitProposalUseCase>()));
        services.TryAddSingleton<GenerateArazzoExamplesUseCase>();
        return services;
    }
}
