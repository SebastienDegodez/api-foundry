using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.TeamContext;

/// <summary>
/// What a team dictionary holds (E1.1, PRD §10): the field it targets and its values as text, in file order.
/// </summary>
public sealed record DictionaryEntries
{
    public DictionaryEntries(string? field, IEnumerable<string> values)
    {
        Field = field;
        Values = new ValueList<string>(values);
    }

    /// <summary>The field it targets; blank or absent when the file names none.</summary>
    public string? Field { get; }

    /// <summary>Its values as text, in file order.</summary>
    public ValueList<string> Values { get; }

    /// <summary>Whether it lacks a field or a value: its dictionary cannot be read.</summary>
    internal bool IsUnreadable() => string.IsNullOrWhiteSpace(Field) || Values.Count == 0;
}
