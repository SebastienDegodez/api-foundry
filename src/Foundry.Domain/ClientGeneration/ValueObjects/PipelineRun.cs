namespace Foundry.Domain.ClientGeneration;

/// <summary>A run of the CI of a repository, as its forge signs it: the identifier of the repository, never its name, and what started it (EP-007).</summary>
public sealed record PipelineRun(string RepositoryId, PipelineTrigger Trigger);
