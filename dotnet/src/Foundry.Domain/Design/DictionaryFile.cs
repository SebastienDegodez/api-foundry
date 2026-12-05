namespace Foundry.Domain.Design;

/// <summary>
/// One dictionary of the team (E1.1): its file name, and its entries, the field it targets and its values as text, in
/// file order. It targets a field whose name, in lower case with letters and digits only, is its own field's.
/// </summary>
public sealed record DictionaryFile(string File, DictionaryEntries Entries)
{
    public DictionaryFile(string file, string field, IEnumerable<string> values)
        : this(file, new DictionaryEntries(field, values))
    {
    }

    /// <summary>The name of the field it targets, as the file writes it.</summary>
    public string Field => Entries.Field;

    internal bool Targets(ValueField valueField) => Entries.Targets(valueField);

    internal bool TargetsAnyOf(ISet<string> normalizedFieldNames) => Entries.TargetsAnyOf(normalizedFieldNames);

    /// <summary>
    /// Whether it targets a field of this name, by the rule of rank 3 (E4.7): its field and the name in lower case
    /// with letters and digits only are the same.
    /// </summary>
    internal bool TargetsName(string name) => Entries.TargetsName(name);

    /// <summary>The source text a value is drawn with: <c>dictionary &lt;file&gt;</c>.</summary>
    internal string Source() => ValueOrigin.Dictionary(File).Source;

    /// <summary>
    /// One of its values that is a value of the field's type, as JSON, drawn with these draws; none when no value has
    /// the field's type.
    /// </summary>
    internal ResolvedValue? ValueFor(ValueField valueField, IDraws draws) =>
        Entries.ValueFor(valueField, draws) is { } value ? new ResolvedValue(value, ValueOrigin.Dictionary(File)) : null;

    /// <summary>Every value of the field's type, in the order these draws give.</summary>
    internal IEnumerable<ResolvedValue> ValuesFor(ValueField valueField, IDraws draws) =>
        Entries.ValuesFor(valueField, draws).Select(value => new ResolvedValue(value, ValueOrigin.Dictionary(File)));
}
