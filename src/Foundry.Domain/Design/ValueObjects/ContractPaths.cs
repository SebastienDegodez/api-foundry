using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>What the paths of a contract hold: its operations and the references the reader could not resolve in them.</summary>
public sealed record ContractPaths(ContractOperations Operations, UnresolvedReferences UnresolvedReferences)
{
    internal ContractOperation? Operation(OperationKey key) => Operations.Find(key);

    internal IReadOnlyList<OperationKey> OperationKeys() => Operations.Keys();

    internal ExampleDesign Design(Func<ContractOperation, ExampleDesign> techniques) => Operations.Design(techniques);
}
