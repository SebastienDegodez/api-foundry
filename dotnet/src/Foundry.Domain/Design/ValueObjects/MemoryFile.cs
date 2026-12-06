using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// One file of the team's promoted memory (E4.2, PRD §10 <c>memory/</c>): its file name and its entries, the field it
/// targets (<c>customer.id</c>) and its values. It targets a field whose path, without its place in the example
/// (<c>request.body</c>, <c>response.body</c>, <c>request.parameters</c>) and its array indexes, ends with its own
/// field, segment by segment, ignoring case: <c>customer.id</c> targets <c>request.body.customer.id</c> and
/// <c>response.body[0].customer.id</c>, not <c>request.body.id</c>.
/// </summary>
public sealed record MemoryFile(string File, DictionaryEntries Entries) : ITargetedFile
{
    public MemoryFile(string file, string field, IEnumerable<string> values)
        : this(file, new DictionaryEntries(field, values))
    {
    }

    /// <summary>The origin of its values: <c>memory &lt;file&gt;</c>.</summary>
    ValueOrigin ITargetedFile.Origin => ValueOrigin.Memory(File);

    bool ITargetedFile.Targets(ValueField valueField) => Targets(valueField);

    internal bool Targets(ValueField valueField)
    {
        var path = Segments(ExamplePlaces.Unplaced(ExamplePlaces.WithoutIndexes(valueField.Path.Text)));
        var field = Segments(Entries.Field);
        return field.Count != 0 && path.Count >= field.Count && path.Skip(path.Count - field.Count).SequenceEqual(field);
    }

    private static List<string> Segments(string dotted) =>
        [.. PlainText.LowerCaseRoot(dotted).Split('.').Select(PlainText.Strip).Where(segment => segment.Length != 0)];
}
