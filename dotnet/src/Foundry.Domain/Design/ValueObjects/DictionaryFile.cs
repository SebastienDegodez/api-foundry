namespace Foundry.Domain.Design;

/// <summary>
/// One dictionary of the team (E1.1): its file name, and its entries, the field it targets and its values as text, in
/// file order. It targets a field whose name, in lower case with letters and digits only, is its own field's.
/// </summary>
public sealed record DictionaryFile(string File, DictionaryEntries Entries) : ITargetedFile
{
    public DictionaryFile(string file, string field, IEnumerable<string> values)
        : this(file, new DictionaryEntries(field, values))
    {
    }

    /// <summary>The name of the field it targets, as the file writes it.</summary>
    public string Field => Entries.Field;

    /// <summary>The origin of its values: <c>dictionary &lt;file&gt;</c>.</summary>
    ValueOrigin ITargetedFile.Origin => ValueOrigin.Dictionary(File);

    internal bool Targets(ValueField valueField) => Entries.Targets(valueField);

    bool ITargetedFile.Targets(ValueField valueField) => Targets(valueField);

    internal bool TargetsAnyOf(ISet<string> normalizedFieldNames) => Entries.TargetsAnyOf(normalizedFieldNames);

    /// <summary>
    /// Whether it targets a field of this name, by the rule of rank 3 (E4.7): its field and the name in lower case
    /// with letters and digits only are the same.
    /// </summary>
    internal bool TargetsName(string name) => Entries.TargetsName(name);
}
