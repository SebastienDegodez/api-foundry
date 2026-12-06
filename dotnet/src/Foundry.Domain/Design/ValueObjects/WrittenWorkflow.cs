using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>One workflow of an existing Arazzo document: its id and its steps, in order.</summary>
public sealed record WrittenWorkflow(string WorkflowId, ValueList<WrittenStep> Steps);
