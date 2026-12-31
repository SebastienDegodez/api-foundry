using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>The design's own model of a REST contract, built only by the contract reader (E1.11): the API it describes and its paths.</summary>
public sealed record RestContract(ApiIdentity Api, ContractPaths Paths) : IExampleContract
{
    public ContractKind Kind => ContractKind.Rest;

    /// <summary>The keys of its operations, in contract order.</summary>
    public IReadOnlyList<OperationKey> OperationKeys() => Paths.OperationKeys();

    /// <summary>The names of every parameter and property the contract declares, in any request or response, at any depth (story #55 AC-03).</summary>
    public IEnumerable<string> FieldNames() => Paths.Operations.FieldNames();

    /// <summary>The statuses this operation declares a response for, in contract order; none for an operation it does not declare.</summary>
    public ValueList<string> DeclaredStatuses(OperationKey key) => Operation(key)?.Specification.Responses.Statuses() ?? [];

    /// <summary>What a request of this operation carries, if the contract declares it.</summary>
    public RequestSpecification? RequestOf(OperationKey key) => Operation(key)?.Specification.Request;

    /// <summary>What this operation exchanges, if the contract declares it.</summary>
    public OperationSpecification? ExchangedBy(OperationKey key) => Operation(key)?.Specification;

    /// <summary>The operation of this key, if the contract declares it.</summary>
    internal ContractOperation? Operation(OperationKey key) => Paths.Operation(key);

    /// <summary>What the techniques design for each operation, joined in contract order.</summary>
    public ExampleDesign Design(Func<ContractOperation, ExampleDesign> techniques) => Paths.Design(techniques);

    /// <summary>The standard techniques when none is selected: every one suits a REST contract.</summary>
    public IReadOnlyList<Technique> Selected(IReadOnlyList<Technique> asked) => asked.Count == 0 ? Technique.Standard() : asked;

    public DispatchPlan Dispatchers(ExampleSet examples, ApiMetadataFolder folder) => DispatchPlan.Of(this, examples, folder);
}
