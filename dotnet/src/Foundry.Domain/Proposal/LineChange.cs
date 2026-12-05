namespace Foundry.Domain.Proposal;

/// <summary>
/// How a line of a file changes between two texts (E5.3): kept, removed from the current text, or added by the
/// revised one; and how far each step moves in the current and the revised lines.
/// </summary>
public enum LineChange
{
    Unchanged,
    Removed,
    Added,
}

/// <summary>How a <see cref="LineChange"/> moves along the two texts.</summary>
internal static class LineChanges
{
    internal static int CurrentStep(this LineChange change) => change == LineChange.Added ? 0 : 1;

    internal static int RevisedStep(this LineChange change) => change == LineChange.Removed ? 0 : 1;
}
