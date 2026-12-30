using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>One query or mutation of a GraphQL API: designed from, or left without example for a reason the report gives.</summary>
public interface IGraphQlCall
{
    OperationKey Key { get; }

    /// <summary>Whether the mock chooses its answer by its arguments; else it always gives the first example.</summary>
    bool IsChosenByArguments { get; }

    /// <summary>The names of the arguments and of the fields it declares, at any depth.</summary>
    IEnumerable<string> FieldNames();

    /// <summary>What the techniques design for it, or why it has none.</summary>
    ExampleDesign Design(Func<ContractOperation, ExampleDesign> techniques);
}
