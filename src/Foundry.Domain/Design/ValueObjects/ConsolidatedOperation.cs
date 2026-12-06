using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>An operation of a consolidated document and what its calls gave.</summary>
public sealed record ConsolidatedOperation(OperationCalls Calls, OperationInference Inference)
{
    public TrafficOperation Operation => Calls.Operation;

    /// <summary>How many calls the operation holds.</summary>
    public int Count => Calls.Calls.Count;

    public ValueList<InferredField> Fields => Inference.Fields;
}
