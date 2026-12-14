using Foundry.Application.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Design;

/// <summary>
/// The decisions the AI gap filling takes before and after the engine answers (E1.7, E4.1, §11 Audit): which gaps are
/// asked, which skill an answer is credited to, which answers may be used, and what the journal keeps of the call.
/// </summary>
public sealed class AiGapAskingTests
{
    private static readonly AiProvider Copilot = new("copilot-cli");
    private static readonly OperationKey Create = new("POST /claims");
    private static readonly ValueField Label = Text("label");
    private static readonly ValueField Note = Text("note", new OperationKey("PATCH /claims/{id}"));
    private static readonly AskedWith With = new("gpt-4.1", []);
    private static readonly AiSkills Skills = new([new AiSkill("tone", "Warm", "Be warm", "tone@abc1234")], []);
    private static readonly EnabledEngine Engine = new(Copilot, "gpt-4.1", EnabledSpaces.Every(), new EngineConnection("copilot-cli", ""));

    [Fact]
    public void ARequestedRegenerationAsksEveryGapAndOtherwiseOnlyTheUnwrittenOnes()
    {
        var written = WrittenAiOutputs.None().With(AnsweredGap.Paired([Label], [new GapAnswer("\"x\"", ValueOrigin.SuggestedBy(Copilot, "gpt-4.1"))]), With);
        var gaps = new[] { Label, Note };

        Assert.Equal(gaps, AiRegeneration.Requested.Asked(gaps, written, With));
        Assert.Equal([Note], AiRegeneration.NotRequested.Asked(gaps, written, With));
    }

    [Fact]
    public void TheReasonOfTheCallFollowsWhetherAPersonAskedAgain()
    {
        Assert.Equal(AiCallReason.RequestedRegeneration, AiRegeneration.Requested.Reason());
        Assert.Equal(AiCallReason.UnwrittenGaps, AiRegeneration.NotRequested.Reason());
    }

    [Fact]
    public void AnAnswerIsCreditedToTheSkillItNamesWhenItWasSentAndASkillNotSentIsIgnored()
    {
        var answer = new AiAnswer("gpt-4.1", [new AiReply("\"a\"", "tone"), new AiReply("\"b\"", "unknown"), new AiReply("\"c\"", null), new AiReply(null, "tone")]);

        var answers = AiAnswer.Of(answer, Copilot, Skills);

        Assert.Equal(ValueOrigin.SuggestedBy(Copilot, "gpt-4.1", "tone@abc1234"), answers[0]!.Origin);
        Assert.Equal(ValueOrigin.SuggestedBy(Copilot, "gpt-4.1"), answers[1]!.Origin);
        Assert.Equal(ValueOrigin.SuggestedBy(Copilot, "gpt-4.1"), answers[2]!.Origin);
        Assert.Null(answers[3]);
        Assert.Empty(AiAnswer.Of(null, Copilot, Skills));
    }

    [Fact]
    public void NoAnswerIsUsedWithoutTheTraceOfItsCallNorWithoutTheEnginesAnswer()
    {
        var answer = new AiAnswer("gpt-4.1", [new AiReply("\"a\"", null)]);
        IReadOnlyList<AnsweredGap> given = AnsweredGap.Paired([Label], AiAnswer.Of(answer, Copilot, Skills));

        Assert.Same(given, AiAnswer.Used(answer, true, given));
        Assert.Null(AiAnswer.Used(answer, false, given));
        Assert.Null(AiAnswer.Used(null, true, given));
    }

    [Fact]
    public void TheJournalKeepsTheModelThatAnsweredOtherwiseTheOneAskedWithTheSkillsAndTheGapsSent()
    {
        var fields = new[] { new AskedField("POST /claims", "request.body.label", "label", "{}") };
        var score = new AiScore(1, 1);

        var answered = AiCalled.Of(Engine, new AiAnswer("gpt-4.1-2026", []), Skills, fields, score, AiCallReason.RequestedRegeneration);
        var silent = AiCalled.Of(Engine, null, new AiSkills([], []), fields, score, AiCallReason.UnwrittenGaps);

        Assert.Equal(new AiCalled(Copilot, "gpt-4.1-2026", "tone@abc1234", "POST /claims request.body.label (label)", score, AiCallReason.RequestedRegeneration), answered);
        Assert.Equal(new AiCalled(Copilot, "gpt-4.1", "gap-filling", "POST /claims request.body.label (label)", score, AiCallReason.UnwrittenGaps), silent);
    }

    [Fact]
    public void TheSkillsAreSentAsTheAiReadsThemAndAskedWithTheirNameDescriptionAndInstructions()
    {
        Assert.Equal(["tone\0Warm\0Be warm"], Skills.Sent());
        Assert.Equal([new AskedSkill("tone", "Warm", "Be warm")], Skills.Asked());
    }

    [Fact]
    public void AGapIsAskedByItsOperationPathNameAndSchemaOnly()
    {
        var asked = AskedField.Of(Label);

        Assert.Equal("POST /claims", asked.Operation);
        Assert.Equal(Label.Path.Text, asked.Path);
        Assert.Equal("label", asked.Name);
        Assert.Equal(Label.Schema.Description(), asked.Schema);
    }

    private static ValueField Text(string name, OperationKey? operation = null) =>
        new(
            operation ?? Create,
            ValuePath.RequestBody().Property(name),
            name,
            new SchemaSpecification(DeclaredValues.None(), new SchemaStructure(SchemaType.Of("string"), SchemaMembers.None())),
            null);
}
