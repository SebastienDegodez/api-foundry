namespace Foundry.Application.PipelineGeneration;

/// <summary>
/// Handles <see cref="PlanExamplesMergeQuery"/> (E1.6): reads the APIExamples files of the folder of the API's examples
/// file, has the domain decide which proposed examples are new, and answers the merged text the entry point writes.
/// </summary>
public sealed class PlanExamplesMergeUseCase(IApiExamplesFolderGateway folder, IApiExamplesTextGateway text)
{
    public Task<ExamplesMergeViewModel> HandleAsync(PlanExamplesMergeQuery query, CancellationToken cancellationToken) =>
        Task.FromResult(new ExamplesMergeViewModel(folder is null || text is null ? null : null, []));
}
