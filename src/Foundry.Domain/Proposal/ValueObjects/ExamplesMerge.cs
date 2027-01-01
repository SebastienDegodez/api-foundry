using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>
/// What merging proposed examples into the files of an API decides (E1.6, #624): the examples added, in proposal order,
/// and those left out because a file already names them, with that file.
/// </summary>
public sealed record ExamplesMerge(ValueList<NamedExample> Added, ValueList<HeldExample> Skipped)
{
    /// <summary>Whether nothing is new: the API's examples file is then left as it is.</summary>
    public bool AddsNothing() => Added.Count == 0;

    /// <summary>The names of the examples added to this operation.</summary>
    public ValueList<string> AddedTo(OperationKey operation) =>
        Added.Where(example => operation.IsReadAs(example.Operation)).Select(example => example.Name).ToValueList();

    /// <summary>The examples of this operation left out.</summary>
    public ValueList<HeldExample> SkippedOf(OperationKey operation) =>
        Skipped.Where(held => operation.IsReadAs(held.Example.Operation)).ToValueList();
}
