namespace Foundry.Domain.ClientGeneration;

/// <summary>A change made to the text of a file: what takes the place of a piece of it, empty when the piece is only removed (FR-505).</summary>
public sealed record CodeEdit(CodeSpan Span, string Text)
{
    /// <summary>
    /// Whether both cannot be made: they change the same piece otherwise, or write at the same place. What is written just before a
    /// piece removed is not in its way.
    /// </summary>
    internal bool Conflicts(CodeEdit other) => this != other && (Overlaps(other) || (Writes() && other.Writes() && Span.Start == other.Span.Start));

    private bool Overlaps(CodeEdit other) => Span.Start < other.Span.End && other.Span.Start < Span.End;

    private bool Writes() => Text.Length > 0;
}
