using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// Rank 5 of PRD §9, <c>generators.format</c> v1: a realistic, fictitious value from a string field's pattern, format
/// or name (<see cref="TextValues"/>), or from a number's range when it declares a maximum
/// (<see cref="NumberValues"/>), as the v1 table of §9 lists them. Each value is made of draws keyed by the team's seed,
/// the algorithm and the field (<see cref="FieldDraws"/>), taken from the <see cref="IDrawSource"/> port, never from a
/// clock: the same seed gives the same values (§11 Reproductibilité). A field it does not recognise gets no value; the
/// next rank is asked, and a free text is only guessed after the AI (<see cref="GuessedTexts"/>).
/// </summary>
internal sealed class FormatGenerators : IValueSource
{
    internal static readonly AlgorithmReference Algorithm = new("generators.format", 1);
    private static readonly ValueOrigin Origin = ValueOrigin.GeneratedBy(Algorithm);

    private readonly FieldDraws draws;
    private readonly TextValues texts;

    internal FormatGenerators(Seed seed, ValueLanguage language, IDrawSource source)
    {
        draws = new FieldDraws(seed, source);
        texts = new TextValues(language);
    }

    public ValueRank Rank => ValueRank.Generators;

    public ResolvedValue? ValueOf(ValueField field)
    {
        var fieldDraws = draws.Of(Algorithm, field);
        var schema = field.Schema;
        var text = schema.IsText() ? texts.ValueOf(field, fieldDraws) : null;
        var json = text is null ? Bounded(schema, fieldDraws) : JsonText.Quoted(text);
        return json is null ? null : new ResolvedValue(new ExampleValue(json), Origin);
    }

    /// <summary>
    /// A number within a range that declares its maximum; a number without maximum is only guessed, by
    /// <see cref="GuessedNumbers"/>, after the AI.
    /// </summary>
    private static string? Bounded(SchemaSpecification schema, IDraws fieldDraws) =>
        schema.Range.Maximum is null ? null : NumberValues.Within(schema, fieldDraws);
}
