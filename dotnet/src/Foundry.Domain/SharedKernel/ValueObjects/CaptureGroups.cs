namespace Foundry.Domain.SharedKernel;

/// <summary>
/// The capturing groups opened so far in a Java pattern, by number and by name. .NET numbers named groups after the
/// others, Java in order: the translation writes every group unnamed and resolves a name to its Java number.
/// </summary>
internal sealed class CaptureGroups
{
    private readonly Dictionary<string, int> names = [];
    private int count;

    /// <summary>How many groups are open or closed so far.</summary>
    internal int Count => count;

    /// <summary>Opens the next group, named or not; a name used twice is refused.</summary>
    internal void Open(string? name)
    {
        count++;
        if (name is not null && !names.TryAdd(name, count))
        {
            throw new PatternSyntaxException();
        }
    }

    /// <summary>The number of the group of that name; a name no group has is refused.</summary>
    internal int Number(string name) => names.TryGetValue(name, out var number) ? number : throw new PatternSyntaxException();
}
