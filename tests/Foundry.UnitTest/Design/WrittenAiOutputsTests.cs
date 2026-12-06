using System.Globalization;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Design;

/// <summary>
/// E1.7, 2nd sentence: the AI outputs written once are taken again, and only an operation never answered, or changed
/// since, is asked. Outcomes through a whole generation are proven by ai-output-reuse.feature. Port of
/// WrittenAiOutputsTest.java.
/// </summary>
public sealed class WrittenAiOutputsTests
{
    private static readonly OperationKey Create = new("POST /claims");
    private static readonly OperationKey Update = new("PATCH /claims/{id}");
    private static readonly ValueOrigin Copilot = ValueOrigin.SuggestedBy(new AiProvider("copilot-cli"), "gpt-4.1");
    private static readonly ValueField Amount = Number(Create, "amount", null);
    private static readonly ValueField Label = Text(Create, "label");
    private static readonly ValueField Change = Number(Update, "amount", null);
    private static readonly AskedWith With = new("gpt-4.1", ["claims-tone@abc1234"]);

    [Fact]
    public void NothingWrittenAsksEveryGap() =>
        Assert.Equal([Amount, Label, Change], WrittenAiOutputs.None().Unwritten([Amount, Label, Change], With));

    [Fact]
    public void TheSameGapsAreNeverAskedAgainAndTakeTheirWrittenAnswers()
    {
        var gaps = new[] { Amount, Label, Change };
        var written = WrittenAiOutputs.None().With(AnsweredGap.Paired(gaps, [Answer("120.00"), null, Answer("80.00")]), With);
        Assert.Empty(written.Unwritten(gaps, With));
        Assert.Equal(
            new Dictionary<ValuePath, GapAnswer> { [Amount.Path] = Answer("120.00")! },
            written.Operations[0].Answers);
        Assert.Equal([Answer("120.00"), null, Answer("80.00")], Answers(written.Answers(gaps, With, [])));
    }

    [Fact]
    public void OnlyTheChangedOperationIsAskedAndItsAnswersReplaceTheFormer()
    {
        var written = WrittenAiOutputs.None().With(AnsweredGap.Paired([Amount, Label, Change], [Answer("120.00"), Answer("\"Hail\""), Answer("80.00")]), With);
        var bounded = Number(Update, "amount", "500");
        var changed = new[] { Amount, Label, bounded };
        var asked = written.Unwritten(changed, With);
        Assert.Equal([bounded], asked);
        Assert.Equal(
            [Answer("120.00"), Answer("\"Hail\""), Answer("450.00")],
            Answers(written.Answers(changed, With, AnsweredGap.Paired(asked, [Answer("450.00")]))));
        var next = written.With(AnsweredGap.Paired(asked, [Answer("450.00")]), With);
        Assert.Empty(next.Unwritten(changed, With));
        Assert.Equal([Change], next.Unwritten([Amount, Label, Change], With));
    }

    [Fact]
    public void AGapAddedToAnOperationAsksTheWholeOperationAgain()
    {
        var written = WrittenAiOutputs.None().With(AnsweredGap.Paired([Amount], [Answer("120.00")]), With);
        Assert.Equal([Amount, Label], written.Unwritten([Amount, Label], With));
    }

    [Fact]
    public void AnotherModelOrAChangedSkillAsksEveryOperationAgain()
    {
        var gaps = new[] { Amount, Change };
        var written = WrittenAiOutputs.None().With(AnsweredGap.Paired(gaps, [Answer("120.00"), Answer("80.00")]), With);
        Assert.Equal(gaps, written.Unwritten(gaps, new AskedWith("gpt-5", With.Skills)));
        Assert.Equal(gaps, written.Unwritten(gaps, new AskedWith(With.Model, ["claims-tone@def5678"])));
        Assert.Equal([null, null], Answers(written.Answers(gaps, new AskedWith("gpt-5", With.Skills), [])));
    }

    [Fact]
    public void AnAnswerTheSchemaRefusesIsNotWritten()
    {
        var gaps = new[] { Amount, Label };
        var written = WrittenAiOutputs.None().With(AnsweredGap.Paired(gaps, [Answer("\"not a number\""), Answer("\"Hail\"")]), With);
        Assert.Equal(
            new Dictionary<ValuePath, GapAnswer> { [Label.Path] = Answer("\"Hail\"")! },
            written.Operations[0].Answers);
        Assert.Empty(written.Unwritten(gaps, With));
    }

    [Fact]
    public void AGapAskedButLeftUnansweredHasNoAnswer()
    {
        var gaps = new[] { Amount, Label };
        Assert.Equal([Answer("120.00"), null], Answers(WrittenAiOutputs.None().Answers(gaps, With, AnsweredGap.Paired(gaps, [Answer("120.00")]))));
    }

    [Fact]
    public void TheLastOutputOfAnOperationIsKept()
    {
        var print = WrittenAiOutputs.None().With(AnsweredGap.Paired([Amount], [Answer("1.00")]), With).Operations[0].Print;
        var written = new WrittenAiOutputs(
        [
            new AnsweredOperation(print, new Dictionary<ValuePath, GapAnswer> { [Amount.Path] = new GapAnswer("1.00", Copilot) }),
            new AnsweredOperation(print, new Dictionary<ValuePath, GapAnswer> { [Amount.Path] = new GapAnswer("2.00", Copilot) }),
        ]);
        Assert.Equal([Answer("2.00")], Answers(written.Answers([Amount], With, [])));
    }

    [Fact]
    public void ThePrintOfAnOperationChangesWithTheSchemaOfItsGaps()
    {
        Assert.Equal(OperationPrint.Of(Update, [Change], With), OperationPrint.Of(Update, [Change, Amount], With));
        Assert.NotEqual(OperationPrint.Of(Update, [Change], With), OperationPrint.Of(Update, [Number(Update, "amount", "500")], With));
        Assert.Throws<ArgumentException>(() => new OperationPrint(Update, "not a digest"));
    }

    private static GapAnswer? Answer(string json) => new(json, Copilot);

    private static GapAnswer?[] Answers(IReadOnlyList<AnsweredGap> answered) => [.. answered.Select(gap => gap.Answer)];

    private static ValueField Number(OperationKey operation, string name, string? maximum) =>
        new(
            operation,
            ValuePath.RequestBody().Property(name),
            name,
            new SchemaSpecification(
                DeclaredValues.None(),
                new SchemaStructure(SchemaType.Of("number"), SchemaMembers.None()),
                new SchemaConstraints(
                    new NumericRange(null, maximum is null ? null : NumericBound.Inclusive(decimal.Parse(maximum, NumberStyles.Float, CultureInfo.InvariantCulture)), null),
                    new TextConstraints(LengthRange.None(), null))),
            null);

    private static ValueField Text(OperationKey operation, string name) =>
        new(
            operation,
            ValuePath.RequestBody().Property(name),
            name,
            new SchemaSpecification(DeclaredValues.None(), new SchemaStructure(SchemaType.Of("string"), SchemaMembers.None())),
            null);
}
