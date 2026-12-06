namespace Foundry.Domain.Design;

/// <summary>
/// The gaps of one design (E4.5, §9 rank 6): a source of rank 6 that answers nothing and notes, once per
/// <see cref="FieldAddress"/> and in the order the design meets them, each scalar field it is asked about, which no
/// rank before it resolved. A design asks it only for a team space that allows the AI; the AI is then asked about these
/// fields, and its answers become the <see cref="AiValues"/> of the next design (<see cref="Filled(IReadOnlyList{GapAnswer?})"/>).
/// </summary>
public sealed class ValueGaps : IValueSource
{
    private readonly OrderedDictionary<FieldAddress, ValueField> fields = [];

    public ValueRank Rank => ValueRank.Ai;

    public ResolvedValue? ValueOf(ValueField field)
    {
        if (field.Schema.IsScalar())
        {
            fields.TryAdd(field.Address, field);
        }
        return null;
    }

    /// <summary>The gaps, in the order the design met them.</summary>
    public IReadOnlyList<ValueField> Fields() => [.. fields.Values];

    /// <summary>
    /// The score of a call (§11 Audit): the gaps asked whose answer, given in their order, the field's schema accepts
    /// (<see cref="ProposedValue"/>), out of the gaps asked; a call that answered nothing scores none of them.
    /// </summary>
    public static AiScore ScoreOf(IReadOnlyList<ValueField> asked, IReadOnlyList<GapAnswer?> given) =>
        new(
            Enumerable.Range(0, Math.Min(asked.Count, given.Count))
                .Count(index => given[index] is { } answer && new ProposedValue(answer.Json).Fits(asked[index])),
            asked.Count);

    /// <summary>
    /// The AI's answers, one per gap in their order, as the values of rank 6 with this origin: an answer is kept only
    /// when it is a JSON number, string or boolean that the field's schema accepts (<see cref="ProposedValue"/>); any
    /// other answer, or none, leaves its gap.
    /// </summary>
    public AiValues Filled(ValueOrigin origin, IReadOnlyList<string?> answers) =>
        Filled([.. answers.Select(answer => answer is null ? null : new GapAnswer(answer, origin))]);

    /// <summary>
    /// The AI's answers, one per gap in their order, each with its own origin (the skill it applied, E4.1), kept as
    /// <see cref="Filled(ValueOrigin, IReadOnlyList{string})"/> keeps them.
    /// </summary>
    public AiValues Filled(IReadOnlyList<GapAnswer?> answers)
    {
        var gaps = Fields();
        return new AiValues(
            new GapAnswers(
                Enumerable.Range(0, Math.Min(gaps.Count, answers.Count))
                    .Where(index => answers[index] is { } answer && new ProposedValue(answer.Json).Fits(gaps[index]))
                    .Select(index => KeyValuePair.Create(gaps[index].Address, Accepted(answers[index]!)))
                    .ToList()));
    }

    private static ResolvedValue Accepted(GapAnswer answer) => new(new ProposedValue(answer.Json).Value(), answer.Origin);
}
