namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// The operations of a contract, first-class collection (EP-004-S04 Q3): one without <c>operationId</c> is not selectable
/// with <c>--ops</c>, it is generated with the whole client or by a filter of a lock that names its path.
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
            ? new GenerationFilters(new OperationFilters(found.Select(pair => pair.Operation!.Filter())), OperationFilters.None)
            : throw new OperationsNotInContractException(unknown);
    }

    /// <summary>
    /// The filters a lock keeps, as they are, once each path it includes names an operation of the contract; refused with
    /// <see cref="LockedOperationsNotInContractException"/>, naming every one that names none: Kiota would leave its operation
    /// out of the client and succeed. A contract none of whose operations is known refuses nothing.
    /// </summary>
    internal GenerationFilters Holding(GenerationFilters locked)
    {
        IReadOnlyList<string> gone = [.. locked.Included.NamingNoneOf(operations.Select(operation => operation.Address)).Patterns()];
        return operations.Count == 0 || gone.Count == 0 ? locked : throw new LockedOperationsNotInContractException(gone);
    }
}
