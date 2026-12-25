namespace Foundry.Domain.ClientGeneration;

/// <summary>A piece of a text, from its first character to the one after its last (FR-505); empty, the place between two characters.</summary>
public sealed record CodeSpan(int Start, int End)
{
    /// <summary>The smallest piece that holds both.</summary>
    internal CodeSpan With(CodeSpan other) => new(Math.Min(Start, other.Start), Math.Max(End, other.End));

    /// <summary>Whether they share a character; an empty piece shares the one it is before.</summary>
    internal bool Meets(CodeSpan other) => Start < Math.Max(other.End, other.Start + 1) && other.Start < Math.Max(End, Start + 1);
}
