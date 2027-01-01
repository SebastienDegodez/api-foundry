using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// The design's own model of a GraphQL schema (E1.11): the API it describes, its queries and its mutations. Of the techniques, only
/// those that vary the arguments suit it: Microcks answers no error of GraphQL, and a schema declares neither status nor state.
/// </summary>
public sealed record GraphQlContract(ApiIdentity Api, GraphQlCalls Calls) : IExampleContract
{
    /// <summary>The techniques that suit a query, in the order of the catalogue.</summary>
    private static readonly Technique[] Suited = [Technique.Nominal, Technique.BoundaryValues, Technique.EquivalencePartitions];

    public ContractKind Kind => ContractKind.GraphQl;

    public IReadOnlyList<OperationKey> OperationKeys() => Calls.Operations();

    public IEnumerable<string> FieldNames() => Calls.FieldNames();

    /// <summary>None: a schema declares no status.</summary>
    public ValueList<string> DeclaredStatuses(OperationKey key) => [];

    /// <summary>
    /// The nominal example and one per value of an enumeration when none is selected: a schema seldom gives a bound. Refused with
    /// <see cref="TechniqueNotForGraphQlException"/>.
    /// </summary>
    public IReadOnlyList<Technique> Selected(IReadOnlyList<Technique> asked)
    {
        if (asked.FirstOrDefault(technique => !Suited.Contains(technique)) is { } unsuited)
        {
            throw new TechniqueNotForGraphQlException(unsuited.Text);
        }

        return asked.Count == 0 ? [Technique.Nominal, Technique.EquivalencePartitions] : asked;
    }

    public ExampleDesign Design(Func<ContractOperation, ExampleDesign> techniques) => Calls.Design(techniques);

    /// <summary>The classes of the calls observed in traffic, one candidate each with the calls it stands for (E2.3, E2.16), and why the others give none.</summary>
    public ReadGraphQl CasesFor(IEnumerable<ObservedGraphQl> observed) => Calls.CasesFor(observed);

    /// <summary>The operations whose first example the mock always gives, among those these classes propose several examples for.</summary>
    public IReadOnlyList<DesignNotice> NoticesOf(ObservedCases cases) => [.. Calls.Hidden(cases)];

    /// <summary>None: Microcks chooses by the arguments itself, or gives the first example.</summary>
    public DispatchPlan Dispatchers(ExampleSet examples, ApiMetadataFolder folder) => new([], folder);
}
