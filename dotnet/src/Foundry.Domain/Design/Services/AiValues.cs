namespace Foundry.Domain.Design;

/// <summary>
/// Rank 6 of PRD §9, the AI a team space allows (E4.5): the accepted answer of a gap, origin
/// <c>ai &lt;provider&gt; &lt;model&gt;</c>, naming the skill it applied when it applied one (E4.1); nothing for any
/// other field, so the AI only fills a gap (principle 2). Pure: its answers are given when it is built
/// (<see cref="ValueGaps.Filled(IReadOnlyList{GapAnswer?})"/>), so the same answers give the same examples.
/// </summary>
public sealed class AiValues : IValueSource
{
    private readonly GapAnswers answers;

    internal AiValues(GapAnswers answers)
    {
        this.answers = answers;
    }

    public ValueRank Rank => ValueRank.Ai;

    /// <summary>How many gaps got an accepted answer.</summary>
    internal int Accepted() => answers.Count();

    public ResolvedValue? ValueOf(ValueField field) => answers.Of(field.Address);
}
