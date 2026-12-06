namespace Foundry.Domain.Design;

/// <summary>The scenario a workflow is built from and the workflow's id.</summary>
public sealed record WorkflowHeading(ScenarioTitle Title, WorkflowId Id);
