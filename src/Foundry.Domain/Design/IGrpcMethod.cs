using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>One method of a gRPC service: designed from, or left without example for a reason the report gives.</summary>
public interface IGrpcMethod
{
    OperationKey Key { get; }

    /// <summary>The names of the fields its messages declare, at any depth.</summary>
    IEnumerable<string> FieldNames();

    /// <summary>What the techniques design for it, or why it has none.</summary>
    ExampleDesign Design(Func<ContractOperation, ExampleDesign> techniques);
}
