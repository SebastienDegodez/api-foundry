namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// The operations of a contract that carry an <c>operationId</c>, first-class collection (EP-004-S04 Q3): an operation
/// without one is not selectable, it is generated only with the whole client.
/// </summary>
public sealed class ClientOperations
{
    private readonly IReadOnlyList<ClientOperation> operations;

    public ClientOperations(IEnumerable<ClientOperation> operations)
    {
        this.operations = [.. operations];
    }

    /// <summary>
    /// The filters that keep the operations selected alone, in the order asked (AC-01); refused with
    /// <see cref="OperationsNotInContractException"/>, naming every one the contract does not name (AC-04).
    /// </summary>
    public GenerationFilters FiltersOf(OperationSelection selection)
    {
        ArgumentNullException.ThrowIfNull(selection);
        var found = selection.Names.Select(name => (Name: name, Operation: operations.FirstOrDefault(operation => operation.Id == name))).ToList();
        IReadOnlyList<string> unknown = [.. found.Where(pair => pair.Operation is null).Select(pair => pair.Name.Value)];
        return unknown.Count == 0
            ? new GenerationFilters(new OperationFilters(found.Select(pair => pair.Operation!.Filter)), OperationFilters.None)
            : throw new OperationsNotInContractException(unknown);
    }
}
