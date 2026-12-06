namespace Foundry.Domain.Design;

/// <summary>A person's decision on a proposed path pattern (E2.12).</summary>
public interface IPathDecision
{
    /// <summary>
    /// What the decision makes of a path whose pattern is, so far, the one decided: none when the decision is about
    /// another pattern or does not fit the path.
    /// </summary>
    DecidedPattern? ApplyTo(DecidedPattern decided, ObservedPath path);

    /// <summary>Whether the decision keeps this path fixed: a correction into that very path.</summary>
    bool KeepsFixed(ObservedPath path);
}
