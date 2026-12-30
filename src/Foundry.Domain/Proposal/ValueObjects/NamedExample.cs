using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>
/// An example as the APIExamples files of an API know it: its operation and its name. Two examples with the same are the
/// same mock for Microcks, whatever their content (E1.6, #624).
/// </summary>
public sealed record NamedExample(OperationKey Operation, string Name)
{
    /// <summary>
    /// Whether a file gives both the same place: it names a query and a mutation of GraphQL by their name alone, and an example a
    /// person wrote does not always tell which one it is of.
    /// </summary>
    internal bool TakesThePlaceOf(NamedExample other) => Name == other.Name && Operation.InExamplesFile() == other.Operation.InExamplesFile();
}
