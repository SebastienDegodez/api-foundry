namespace Foundry.Domain.Access;

/// <summary>A run of a pipeline, as the token its forge signed for it tells: the repository it runs in, and what started it (EP-007).</summary>
public sealed record WorkflowRun(WorkflowRepository Repository, WorkflowStart Start);
