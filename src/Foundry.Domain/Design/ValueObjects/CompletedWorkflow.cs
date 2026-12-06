using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>A workflow of an existing Arazzo and what each of its steps is given.</summary>
public sealed record CompletedWorkflow(string WorkflowId, ValueList<CompletedStep> Steps);
