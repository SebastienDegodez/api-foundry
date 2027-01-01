using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// A contract examples are designed from (E1.11): the REST one, by request and response, the one of an API of events, by
/// message, the one of a GraphQL API, by query and mutation, or the one of a gRPC service, by method. The techniques work on a schema either way; the contract says what it offers them and how what they design is
/// written.
/// </summary>
public interface IExampleContract
{
    ApiIdentity Api { get; }

    ContractKind Kind { get; }

    /// <summary>The keys of its operations, in contract order.</summary>
    IReadOnlyList<OperationKey> OperationKeys();

    /// <summary>The names of every field it declares, at any depth.</summary>
    IEnumerable<string> FieldNames();

    /// <summary>The statuses this operation declares a response for; none for one that answers nothing.</summary>
    ValueList<string> DeclaredStatuses(OperationKey key);

    /// <summary>The techniques to run for those a person selected: its standard ones when none is; refused when one does not suit it.</summary>
    IReadOnlyList<Technique> Selected(IReadOnlyList<Technique> asked);

    /// <summary>What the techniques design for each operation, joined in contract order.</summary>
    ExampleDesign Design(Func<ContractOperation, ExampleDesign> techniques);

    /// <summary>The dispatchers these examples need in the mock, beside those of the folder of the API (#626).</summary>
    DispatchPlan Dispatchers(ExampleSet examples, ApiMetadataFolder folder);
}
