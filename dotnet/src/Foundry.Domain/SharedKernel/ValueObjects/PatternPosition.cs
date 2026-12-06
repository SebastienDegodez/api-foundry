namespace Foundry.Domain.SharedKernel;

/// <summary>
/// Where the translation of a Java pattern stands: the place of the next character and how many groups and classes are
/// open. Shared by the readers of one translation, whatever their mode; a pattern nested deeper than
/// <see cref="MaximumDepth"/> is refused (the translation recurses once per level).
/// </summary>
internal sealed class PatternPosition
{
    /// <summary>How many groups and classes may be open at once.</summary>
    internal const int MaximumDepth = 100;

    private int place;
    private int depth;

    internal int Place => place;

    /// <summary>The place moves <paramref name="count"/> characters on; the place it held is returned.</summary>
    internal int Advance(int count)
    {
        var held = place;
        place += count;
        return held;
    }

    internal void MoveTo(int reached) => place = reached;

    /// <summary>A group or a class is opened: refused past <see cref="MaximumDepth"/>.</summary>
    internal void Enter()
    {
        depth++;
        if (depth > MaximumDepth)
        {
            throw new PatternSyntaxException();
        }
    }

    /// <summary>The group or class opened last is closed.</summary>
    internal void Leave() => depth--;
}
