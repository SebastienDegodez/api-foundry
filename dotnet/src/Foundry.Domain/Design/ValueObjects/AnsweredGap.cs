namespace Foundry.Domain.Design;

/// <summary>
/// A gap and the AI's answer for it, if any (E4.5): the field and its answer travel together, so that no answer is ever
/// read as the answer of another field. <see cref="Paired"/> is the only place that aligns answers on gaps by their
/// order, the order of the question.
/// </summary>
public sealed record AnsweredGap(ValueField Gap, GapAnswer? Answer)
{
    /// <summary>
    /// Each gap asked with the answer given at its place in the question; a gap past the last answer given has none, an
    /// answer past the last gap is ignored.
    /// </summary>
    public static IReadOnlyList<AnsweredGap> Paired(IReadOnlyList<ValueField> asked, IReadOnlyList<GapAnswer?> given) =>
        [.. asked.Select((gap, index) => new AnsweredGap(gap, index < given.Count ? given[index] : null))];

    /// <summary>Whether the answer is a JSON value the field's schema accepts (<see cref="ProposedValue"/>).</summary>
    public bool Accepted() => Answer is { } answer && new ProposedValue(answer.Json).Fits(Gap);
}
