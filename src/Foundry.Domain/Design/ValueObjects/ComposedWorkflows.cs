using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>The workflow of each scenario read, and what was not read.</summary>
public sealed record ComposedWorkflows(ValueList<ScenarioWorkflow> Workflows, WorkflowOmissions Omissions);
