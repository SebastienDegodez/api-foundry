namespace Foundry.Domain.Design;

/// <summary>
/// A person corrects a proposed pattern into another of the same shape: a parameter renamed (<c>/carts/{cartId}</c> →
/// <c>/carts/{basketId}</c>) or written as the fixed segment it is (<c>/orders/{orderId}</c> → <c>/orders/history</c>);
/// refused with <see cref="PathCorrectionInvalidException"/> otherwise, or for a generic name (E2.8, E2.12).
/// </summary>
public sealed record PathCorrection : IPathDecision
{
    public PathCorrection(PathPattern proposed, PathPattern corrected)
    {
        if (!corrected.Corrects(proposed))
        {
            throw new PathCorrectionInvalidException(proposed.Text(), corrected.Text());
        }

        Proposed = proposed;
        Corrected = corrected;
    }

    public PathPattern Proposed { get; }

    public PathPattern Corrected { get; }

    /// <summary>The corrected pattern, for a path of the proposed pattern that fits it.</summary>
    public DecidedPattern? ApplyTo(DecidedPattern decided, ObservedPath path) =>
        decided.Pattern.Text() == Proposed.Text() && Corrected.Text() != Proposed.Text() && Corrected.Fits(path)
            ? new DecidedPattern(Corrected, PatternStatus.Corrected)
            : null;

    /// <summary>Whether the correction keeps this path fixed: a pattern without parameter, that path.</summary>
    public bool KeepsFixed(ObservedPath path) => Corrected.NamedSegments().Count == 0 && Corrected.Text() == path.Value;
}
