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
    /// The score of a call (§11 Audit): the gaps asked whose answer the field's schema accepts
    /// (<see cref="AnsweredGap.Accepted"/>), out of the gaps asked; a call that answered nothing scores none of them.
    /// </summary>
    public static AiScore ScoreOf(IReadOnlyList<AnsweredGap> asked) => new(asked.Count(gap => gap.Accepted()), asked.Count);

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
    public AiValues Filled(IReadOnlyList<GapAnswer?> answers) => Accepted(AnsweredGap.Paired(Fields(), answers));

    /// <summary>The accepted answers of the gaps, as the values of rank 6, each with its own origin.</summary>
    public static AiValues Accepted(IReadOnlyList<AnsweredGap> answered) =>
        new(
            new GapAnswers(
                answered.Where(gap => gap.Accepted())
                    .Select(gap => KeyValuePair.Create(gap.Gap.Address, new ResolvedValue(new ProposedValue(gap.Answer!.Json).Value(), gap.Answer.Origin)))
                    .ToList()));
}
