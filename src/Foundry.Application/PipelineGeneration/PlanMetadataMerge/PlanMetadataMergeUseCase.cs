namespace Foundry.Application.PipelineGeneration;

/// <summary>Handles <see cref="PlanMetadataMergeQuery"/> (#626 AC-07).</summary>
public sealed class PlanMetadataMergeUseCase(IApiExamplesFolderGateway folder, IApiMetadataText text)
{
    public Task<MetadataMergeViewModel> HandleAsync(PlanMetadataMergeQuery query, CancellationToken cancellationToken) =>
        Task.FromResult(new MetadataMergeViewModel(folder == text as object ? query.Into : null));
}
