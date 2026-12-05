using System.Text.RegularExpressions;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// One file of the team's promoted memory (E4.2, PRD §10 <c>memory/</c>): its file name and its entries, the field it
/// targets (<c>customer.id</c>) and its values. It targets a field whose path, without its place in the example
/// (<c>request.body</c>, <c>response.body</c>, <c>request.parameters</c>) and its array indexes, ends with its own
/// field, segment by segment, ignoring case: <c>customer.id</c> targets <c>request.body.customer.id</c> and
/// <c>response.body[0].customer.id</c>, not <c>request.body.id</c>.
/// </summary>
public sealed partial record MemoryFile(string File, DictionaryEntries Entries)
{
    public MemoryFile(string file, string field, IEnumerable<string> values)
        : this(file, new DictionaryEntries(field, values))
    {
    }

    internal bool Targets(ValueField valueField)
    {
        var path = Segments(Place().Replace(Indexes().Replace(valueField.Path.Text, string.Empty), string.Empty, 1));
        var field = Segments(Entries.Field);
        return field.Count != 0 && path.Count >= field.Count && path.Skip(path.Count - field.Count).SequenceEqual(field);
    }

    /// <summary>The source text a value is drawn with: <c>memory &lt;file&gt;</c>.</summary>
    internal string Source() => ValueOrigin.Memory(File).Source;

    /// <summary>One of its values of the field's type, drawn with these draws.</summary>
    internal ResolvedValue? ValueFor(ValueField valueField, IDraws draws) =>
        Entries.ValueFor(valueField, draws) is { } value ? new ResolvedValue(value, ValueOrigin.Memory(File)) : null;

    /// <summary>Every value of the field's type, in the order these draws give.</summary>
    internal IEnumerable<ResolvedValue> ValuesFor(ValueField valueField, IDraws draws) =>
        Entries.ValuesFor(valueField, draws).Select(value => new ResolvedValue(value, ValueOrigin.Memory(File)));

    private static List<string> Segments(string dotted) =>
        [.. PlainText.LowerCaseRoot(dotted).Split('.').Select(PlainText.Strip).Where(segment => segment.Length != 0)];

    [GeneratedRegex("\\A(?:request\\.parameters|request\\.body|response\\.body)")]
    private static partial Regex Place();

    [GeneratedRegex("\\[[0-9]+\\]")]
    private static partial Regex Indexes();
}
