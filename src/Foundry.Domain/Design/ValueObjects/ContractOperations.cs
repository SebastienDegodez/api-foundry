using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// The operations of a contract, in contract order: at least one, and no operation key twice; and the credential each
/// secured one requires (#626).
/// </summary>
public sealed class ContractOperations
{
    private readonly IReadOnlyList<ContractOperation> operations;
    private readonly Dictionary<OperationKey, RequiredCredential> credentials;

    public ContractOperations(IReadOnlyList<ContractOperation> operations)
        : this(operations, new Dictionary<OperationKey, RequiredCredential>())
    {
    }

    public ContractOperations(IReadOnlyList<ContractOperation> operations, IReadOnlyDictionary<OperationKey, RequiredCredential> credentials)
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
        this.credentials = new Dictionary<OperationKey, RequiredCredential>(credentials);
    }

    /// <summary>The credential the operation requires; none when it is not secured or accepts an anonymous call.</summary>
    internal RequiredCredential? Credential(OperationKey key) => credentials.GetValueOrDefault(key);

    internal ContractOperation? Find(OperationKey key) =>
        operations.FirstOrDefault(operation => operation.Operation.Equals(key));

    internal IReadOnlyList<OperationKey> Keys() => operations.Select(operation => operation.Operation).ToValueList();

    internal IEnumerable<string> FieldNames() => operations.SelectMany(operation => operation.Specification.FieldNames());

    internal ExampleDesign Design(Func<ContractOperation, ExampleDesign> techniques) =>
        operations.Select(techniques).Aggregate(ExampleDesign.None(), (design, other) => design.Plus(other));
}
