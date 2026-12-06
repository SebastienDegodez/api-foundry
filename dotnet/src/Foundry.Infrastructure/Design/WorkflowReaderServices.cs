using Foundry.Application.Design;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// Composition of the readers the workflow and scenario routes need (EP-014-S03): the Gherkin scenarios of a feature
/// (<see cref="GherkinScenarioReader"/>), the workflows of an existing Arazzo document (<see cref="YamlArazzoReader"/>) and
/// what a contract offers a workflow (<see cref="OpenApiWorkflowContracts"/>). Each is stateless, read once, registered
/// only when nothing else is (a test double wins).
/// </summary>
public static class WorkflowReaderServices
{
    public static IServiceCollection AddFoundryWorkflowReaders(this IServiceCollection services)
    {
        services.TryAddSingleton<IScenarioReaderGateway, GherkinScenarioReader>();
        services.TryAddSingleton<IArazzoReaderGateway, YamlArazzoReader>();
        services.TryAddSingleton<IWorkflowContractsGateway, OpenApiWorkflowContracts>();
        return services;
    }
}
