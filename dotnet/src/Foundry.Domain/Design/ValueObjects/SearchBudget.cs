namespace Foundry.Domain.Design;

/// <summary>
/// How many steps a bounded search may still take (E3.5): each step spends one, and a search stops where none is left;
/// whether a step was refused is reported, never an error.
/// </summary>
internal sealed class SearchBudget(int steps)
{
    private int left = steps;
    private bool refused;

    /// <summary>Whether one more step may be taken; it is spent when it may.</summary>
    internal bool Spend()
    {
        var available = left > 0;
        left = Math.Max(0, left - 1);
        refused = refused || !available;
        return available;
    }

    /// <summary>Whether a step was refused: the search stopped on its bound.</summary>
    internal bool Exhausted() => refused;
}
