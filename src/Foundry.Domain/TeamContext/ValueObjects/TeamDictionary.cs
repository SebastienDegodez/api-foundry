using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Domain.TeamContext;

/// <summary>
/// One dictionary of a team space (E1.1, PRD §10): its file name, and its entries, the field it targets and its values
/// as text, in file order. A dictionary without field or without value is refused with
/// <see cref="DictionaryNotReadableException"/>.
/// </summary>
#pragma warning disable CA1711 // The business name: a dictionary of a team space, not an IDictionary.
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

    /// <summary>
    /// Whether the field it targets names a credential (<c>password</c>, <c>userPwd</c>…), as <see cref="CredentialName"/>
    /// reads it: test passwords a team keeps are flagged to who reads them, never refused, their values masked
    /// (<see cref="DisclosedValues"/>).
    /// </summary>
    public bool NamesCredential() => new CredentialName(Field).IsCredential();

    /// <summary>
    /// Its values as an agent may read them (NFR-04): each of them, in file order, but none when its field names a
    /// credential; such a dictionary is flagged with its name and field, its values masked.
    /// </summary>
    public IReadOnlyList<string> DisclosedValues() => NamesCredential() ? [] : Values;
}
#pragma warning restore CA1711
