using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Domain.TeamContext;

/// <summary>
/// The files of a team space's <c>.foundry/memory/</c> (E4.2, PRD §10), in file-name order, each a field and its values as
/// a dictionary holds them: the memory promoted by pull request.
/// </summary>
public sealed record MemoryFiles(ValueList<TeamDictionary> Files)
{
    /// <summary>Whether a file of this field already holds this value.</summary>
    public bool Hold(LearnedValue learned) =>
        Files.Where(file => learned.Field.IsNamed(file.Field)).Any(file => file.Values.Contains(learned.Value.Text));

    /// <summary>The first file whose field is this one; none when no file holds it.</summary>
    public DictionaryName? FileFor(MemoryField field) =>
        Files.Where(file => field.IsNamed(file.Field)).Select(file => file.Name).FirstOrDefault();

    /// <summary>
    /// The file a promotion creates for a field no file holds: <c>&lt;field&gt;.yaml</c>, or <c>&lt;field&gt;-2.yaml</c>,
    /// <c>-3</c> and on when a file of that name holds another field.
    /// </summary>
    public DictionaryName NewFileFor(MemoryField field)
    {
        var taken = Files.Select(file => file.Name.Value.ToLowerInvariant()).ToHashSet(StringComparer.Ordinal);
        // Stryker disable once Linq : int.MaxValue ranks for a finite set of files, First never runs out
        return Enumerable.Range(1, int.MaxValue).Select(field.FileName).First(name => !taken.Contains(name.Value.ToLowerInvariant()));
    }
}
