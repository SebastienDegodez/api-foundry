using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>The operations of a contract, in contract order: at least one, and no operation key twice.</summary>
public sealed class ContractOperations
{
    private readonly IReadOnlyList<ContractOperation> operations;

    public ContractOperations(IReadOnlyList<ContractOperation> operations)
    {
        if (operations.Count == 0)
        {
            throw new ContractWithoutOperationException();
        }

        var keys = new HashSet<OperationKey>();
        if (operations.Select(operation => operation.Operation).FirstOrDefault(key => !keys.Add(key)) is { } duplicate)
        {
            throw new DuplicateOperationException(duplicate);
        }

        this.operations = [.. operations];
    }

    internal ContractOperation? Find(OperationKey key) =>
        operations.FirstOrDefault(operation => operation.Operation.Equals(key));

    internal IReadOnlyList<OperationKey> Keys() => operations.Select(operation => operation.Operation).ToValueList();

    internal IEnumerable<string> FieldNames() => operations.SelectMany(operation => operation.Specification.FieldNames());

    internal ExampleDesign Design(Func<ContractOperation, ExampleDesign> techniques) =>
        operations.Select(techniques).Aggregate(ExampleDesign.None(), (design, other) => design.Plus(other));
}
