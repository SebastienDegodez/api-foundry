using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// The team files of one rank of PRD §9 (dictionaries, promoted memory), in file-name order: for a field, the first file
/// that targets it and holds a value of its type answers, with the origin of that file. The value is drawn with draws
/// keyed by the team's seed, the file (its origin's source) and the field, from the <see cref="IDrawSource"/> port: the
/// same files and seed give the same value (E1.7, §11 Reproductibilité).
/// </summary>
internal sealed class RankedFiles
{
    private readonly FieldDraws draws;
    private readonly IReadOnlyList<ITargetedFile> files;

    internal RankedFiles(Seed seed, IEnumerable<ITargetedFile> files, IDrawSource source)
    {
        draws = new FieldDraws(seed, source);
        this.files = [.. files];
    }

    internal ResolvedValue? ValueOf(ValueField field) =>
        files.Where(file => file.Targets(field))
            .Select(file => file.Entries.ValueFor(field, Draws(file, field)) is { } value ? new ResolvedValue(value, file.Origin) : null)
            .OfType<ResolvedValue>()
            .FirstOrDefault();

    /// <summary>
    /// Every value of the files that target the field, each file in the order its draws give, for a path parameter that
    /// needs another value than the first (PRD §5).
    /// </summary>
    internal IEnumerable<ResolvedValue> AlternativesOf(ValueField field) =>
        files.Where(file => file.Targets(field))
            .SelectMany(file => file.Entries.ValuesFor(field, Draws(file, field)).Select(value => new ResolvedValue(value, file.Origin)));

    private IDraws Draws(ITargetedFile file, ValueField field) => draws.Of(file.Origin.Source, field);
}
