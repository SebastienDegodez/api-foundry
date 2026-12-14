using System.Collections;

namespace Foundry.Domain.TeamContext;

/// <summary>The dictionaries of one team space, first-class collection.</summary>
public sealed class DictionaryNames : IEnumerable<DictionaryName>
{
    private readonly IReadOnlyList<DictionaryName> names;

    public DictionaryNames(IEnumerable<DictionaryName> names)
    {
        this.names = [.. names];
    }

    public static DictionaryNames None { get; } = new([]);

    public bool Contains(DictionaryName name) => names.Contains(name);

    public IEnumerator<DictionaryName> GetEnumerator() => names.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
