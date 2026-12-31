using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>An operation of a GraphQL schema no example is designed for, reported with its reason: the mock does not serve it, or it is past the bound of a generation.</summary>
public sealed record UnservedGraphQlCall(OperationKey Key, GapReason Reason) : IGraphQlCall
{
    public bool IsChosenByArguments => true;

    public IEnumerable<string> FieldNames() => [];

    public ExampleDesign Design(Func<ContractOperation, ExampleDesign> techniques) =>
        new(new ExampleSet([]), [new CoverageGap(Key, string.Empty, ExampleLabel.Of(Technique.Nominal), Reason)], []);
}
