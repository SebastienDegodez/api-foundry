namespace Foundry.Application.PipelineGeneration;

/// <summary>
/// Read model of <see cref="PlanMetadataMergeQuery"/>: the text to write at the API's APIMetadata file; none when no
/// dispatcher of the proposal is new to it, the file then left as it is.
/// </summary>
public sealed record MetadataMergeViewModel(string? Merged);
