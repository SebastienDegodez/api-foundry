using Foundry.Application.Design;
using Foundry.Infrastructure.Ai;

namespace Foundry.UnitTest.AiAdapters;

/// <summary>
/// The answer of an AI engine, untrusted (E4.5, E4.1): its first JSON object, however it is wrapped, a value per gap plain
/// or in an object naming the skill that shaped it (a text of at most 64 characters), a number that would be written as
/// a billion digits no value.
/// </summary>
public sealed class AiAnswerTextTests
{
    private static IReadOnlyList<AiReply>? Replies(string text, int gaps)
    {
        using var answer = AiAnswerText.JsonObject(text);
        return answer is null ? null : [.. AiAnswerText.Replies(answer.RootElement, gaps)];
    }

    [Fact]
    public void AValueIsPlainOrHeldUnderValueWithTheSkillItNames()
    {
        var replies = Replies(
            $$$"""
            {"1": "plain", "2": {"value": 12.50, "skill": "acme-contract-numbers"}, "3": {"skill": "no-value"},
             "4": {"value": {"nested": 1}, "skill": "s"}, "5": {"value": false, "skill": ["list"]},
             "6": {"value": "x", "skill": "{{{new string('s', 65)}}}"}}
            """,
            7);

        Assert.Equal(
            [
                new AiReply("\"plain\"", null),
                new AiReply("12.50", "acme-contract-numbers"),
                new AiReply(null, "no-value"),
                new AiReply(null, "s"),
                new AiReply("false", null),
                new AiReply("\"x\"", null),
                new AiReply(null, null),
            ],
            replies);
    }

    [Fact]
    public void ASkillNameOfSixtyFourCharactersIsRead() =>
        Assert.Equal([new AiReply("1", new string('s', 64))], Replies($$$"""{"1": {"value": 1, "skill": "{{{new string('s', 64)}}}"}}""", 1));

    [Theory]
    [InlineData("Sure, here are the values:\n{\"1\": 12.50}\nHope it helps.")]
    [InlineData("```json\n{\"1\": 12.50}\n```")]
    [InlineData("{\"1\": 12.50} and then {\"2\": 3}")]
    public void TheFirstObjectIsReadWhateverWrapsIt(string text) => Assert.Equal([new AiReply("12.50", null)], Replies(text, 1));

    [Theory]
    [InlineData("I cannot help with that.")]
    [InlineData("[1, 2, 3]")]
    [InlineData("{not json}")]
    [InlineData("} {")]
    [InlineData("")]
    public void ATextWithoutAJsonObjectIsNoAnswer(string text) => Assert.Null(Replies(text, 1));

    [Fact]
    public void ANumberKeepsItsDigitsAndAHugeExponentIsNoValue() =>
        Assert.Equal(
            [
                new AiReply(null, null),
                new AiReply("12.50", null),
                new AiReply(null, null),
                new AiReply("100", null),
                new AiReply("0.0015", null),
                new AiReply("-7", null),
                new AiReply("12345678901234567890", null),
            ],
            Replies("""{"1": 1e999999999, "2": 12.50, "3": 1e-999999999, "4": 1e2, "5": 1.5e-3, "6": -7, "7": 12345678901234567890}""", 7));

    [Fact]
    public void AnExponentAtTheEdgeOfIntegersIsNoValueAndNeverAnError() =>
        Assert.Equal(
            [new AiReply(null, null), new AiReply(null, null), new AiReply(null, null), new AiReply(null, null)],
            Replies("""{"1": 1e-2147483648, "2": 1.0e-2147483647, "3": 1e2147483647, "4": 12345.678e-2147483647}""", 4));

    [Fact]
    public void ANumberWhoseExponentNoIntegerHoldsOrThatIsTooLongMakesTheTextNoAnswer()
    {
        Assert.Null(Replies("""{"1": 1e99999999999, "2": 12.50}""", 2));
        Assert.Null(Replies("{\"1\": " + new string('9', 600) + "}", 1));
    }

    [Fact]
    public void ADocumentNestedBeyondItsBoundIsNoAnswer()
    {
        var deep = new string('[', 40) + new string(']', 40);

        Assert.Null(Replies("{\"1\": " + deep + "}", 1));
        Assert.NotNull(Replies("{\"1\": " + new string('[', 20) + new string(']', 20) + "}", 1));
    }

    [Fact]
    public void AKeyWrittenTwiceKeepsItsLastValueAndOnlyScalarsAreValues() =>
        Assert.Equal(
            [new AiReply("2", null), new AiReply(null, null), new AiReply(null, null), new AiReply("\"ü<>\"", null)],
            Replies("""{"1": 1, "1": 2, "2": null, "3": [1], "4": "ü<>"}""", 4));
}
