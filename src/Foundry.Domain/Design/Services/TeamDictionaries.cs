using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// Rank 3 of PRD §9, the team's dictionaries (E1.1, E1.8): for a field, the first dictionary, in file-name order,
/// that targets it and holds a value of its type answers, origin <c>dictionary &lt;file&gt;</c>. The value is drawn
/// with draws keyed by the team's seed, the dictionary and the field: the same contract, dictionary and seed give
/// the same value (E1.7). The draws come from the <see cref="IDrawSource"/> port, never from a platform random. Also
/// tells which dictionaries target a field the contract does not have.
/// </summary>
public sealed class TeamDictionaries : IValueSource
{
    private readonly RankedFiles ranked;
    private readonly IReadOnlyList<DictionaryFile> dictionaries;

    /// <summary>The team's dictionaries, drawing from the source of draws keyed by the team's seed.</summary>
    public TeamDictionaries(Seed seed, IReadOnlyList<DictionaryFile> dictionaries, IDrawSource source)
    {
        this.dictionaries = [.. dictionaries];
        ranked = new RankedFiles(seed, this.dictionaries, source);
    }

    public ValueRank Rank => ValueRank.Dictionary;

    public ResolvedValue? ValueOf(ValueField field) => ranked.ValueOf(field);

    /// <summary>
    /// Every value of the dictionaries that target the field, each dictionary in the order its draws give, for a
    /// path parameter that needs another value than the first (PRD §5).
    /// </summary>
    public IEnumerable<ResolvedValue> AlternativesOf(ValueField field) => ranked.AlternativesOf(field);

    /// <summary>The dictionaries whose targeted field the contract does not have.</summary>
    public IReadOnlyList<UnusedDictionaryTarget> UnusedIn(IExampleContract contract)
    {
        HashSet<string> fields = [.. contract.FieldNames().Select(ValueField.Normalized)];
        return [.. dictionaries.Where(dictionary => !dictionary.TargetsAnyOf(fields))
            .Select(dictionary => new UnusedDictionaryTarget(dictionary.File, dictionary.Field))];
    }
}
