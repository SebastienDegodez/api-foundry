using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>
/// What merging proposed dispatchers into the API's APIMetadata file decides (#626 AC-07): the operations whose dispatcher
/// is added, in proposal order. An APIMetadata file keys a dispatcher by its operation alone, where the examples are keyed
/// by operation and name (<see cref="HeldExamples"/>): an operation whose dispatcher the file already fixes keeps it, never
/// replaced.
/// </summary>
public sealed record DispatchersMerge(ValueList<OperationKey> Added)
{
    /// <summary>The proposed operations whose dispatcher the file does not fix yet.</summary>
    public static DispatchersMerge Of(ValueList<OperationKey> fixedInFile, ValueList<OperationKey> proposed) =>
        new(proposed.Where(operation => !fixedInFile.Contains(operation)).ToValueList());

    /// <summary>Whether nothing is new: the API's APIMetadata file is then left as it is.</summary>
    public bool AddsNothing() => Added.Count == 0;
}
