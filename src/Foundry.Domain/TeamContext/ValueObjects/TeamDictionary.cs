using Foundry.Domain.TeamSpace;

namespace Foundry.Domain.TeamContext;

/// <summary>
/// One dictionary of a team space (E1.1, PRD §10): its file name, and its entries, the field it targets and its values
/// as text, in file order. A dictionary without field or without value is refused with
/// <see cref="DictionaryNotReadableException"/>.
/// </summary>
#pragma warning disable CA1711 // The Java name, kept: a dictionary of a team space, not an IDictionary.
public sealed record TeamDictionary
{
    public TeamDictionary(DictionaryName name, DictionaryEntries entries)
    {
        Name = name;
        Entries = entries.IsUnreadable() ? throw new DictionaryNotReadableException(name) : entries;
    }

    public TeamDictionary(DictionaryName name, string? field, IEnumerable<string> values)
        : this(name, new DictionaryEntries(field, values))
    {
    }

    public DictionaryName Name { get; }

    public DictionaryEntries Entries { get; }

    /// <summary>The name of the field it targets, as the file writes it.</summary>
    public string Field => Entries.Field!;

    /// <summary>Its values as text, in file order.</summary>
    public IReadOnlyList<string> Values => Entries.Values;
}
#pragma warning restore CA1711
