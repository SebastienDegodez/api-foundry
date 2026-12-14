using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>The design's own model of a REST contract, built only by the contract reader (E1.11): the API it describes and its paths.</summary>
public sealed record RestContract(ApiIdentity Api, ContractPaths Paths)
{
    /// <summary>The keys of its operations, in contract order.</summary>
    public IReadOnlyList<OperationKey> OperationKeys() => Paths.OperationKeys();

    /// <summary>The names of every parameter and property the contract declares, in any request or response, at any depth (story #55 AC-03).</summary>
    public IEnumerable<string> FieldNames() => Paths.Operations.FieldNames();

    /// <summary>The operation of this key, if the contract declares it.</summary>
    internal ContractOperation? Operation(OperationKey key) => Paths.Operation(key);

    /// <summary>The credential the operation requires, if it is secured (#626).</summary>
    internal RequiredCredential? Credential(OperationKey key) => Paths.Operations.Credential(key);

    /// <summary>What the techniques design for each operation, joined in contract order.</summary>
    public ExampleDesign Design(Func<ContractOperation, ExampleDesign> techniques) => Paths.Design(techniques);
}
