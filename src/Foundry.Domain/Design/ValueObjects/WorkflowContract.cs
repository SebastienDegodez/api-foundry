namespace Foundry.Domain.Design;

/// <summary>
/// What a contract offers an Arazzo workflow (E3.2, E3.4): the source description the workflow names and the operations
/// its steps may call. Built only by the <c>WorkflowContracts</c> gateway.
/// </summary>
public sealed record WorkflowContract(WorkflowSource Source, WorkflowOperations Operations);
