using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>The operations of a contract a workflow step may call, in contract order.</summary>
public sealed record WorkflowOperations(ValueList<WorkflowOperation> Operations)
{
    internal WorkflowOperation? Find(OperationKey key) => Operations.FirstOrDefault(operation => operation.Key.Equals(key));
}
