using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// Rank 4 of PRD §9, the memory a team promoted by pull request into <c>.foundry/memory/</c> (E4.2): for a field no
/// earlier rank resolved, the first memory file, in file-name order, that targets it and holds a value of its type
/// answers, origin <c>memory &lt;file&gt;</c>. The value is drawn with draws keyed by the team's seed, the file and the
/// field, from the <see cref="IDrawSource"/> port: the same files and seed give the same value (§11
/// Reproductibilité). Only the files of the repository count; what Foundry learned but nobody promoted never does.
/// </summary>
public sealed class PromotedMemory : IValueSource
{
    private readonly FieldDraws draws;
    private readonly IReadOnlyList<MemoryFile> files;

    /// <summary>The team's memory files, drawing from the source keyed by its seed.</summary>
    public PromotedMemory(Seed seed, IEnumerable<MemoryFile> files, IDrawSource source)
    {
        draws = new FieldDraws(seed, source);
        this.files = [.. files];
    }

    public ValueRank Rank => ValueRank.Memory;

    public ResolvedValue? ValueOf(ValueField field) =>
        files.Where(file => file.Targets(field))
            .Select(file => file.ValueFor(field, draws.Of(file.Source(), field)))
            .FirstOrDefault(value => value is not null);

    /// <summary>
    /// Every value of the files that target the field, for a path parameter that needs another value than the first
    /// (PRD §5).
    /// </summary>
    public IEnumerable<ResolvedValue> AlternativesOf(ValueField field) =>
        files.Where(file => file.Targets(field)).SelectMany(file => file.ValuesFor(field, draws.Of(file.Source(), field)));
}
