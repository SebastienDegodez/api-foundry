using Foundry.Application.Design;

namespace Foundry.UnitTest.Design;

/// <summary>
/// The input of an AI call as the journal keeps it (§11 Audit, story #57 AC-03): where each gap is, never its schema nor
/// a value, and bounded. Port of AiCallInputTest.java.
/// </summary>
public sealed class AiCallInputTests
{
    [Fact]
    public void OneLinePerGapWithoutItsSchema() =>
        Assert.Equal(
            "POST /pastry request.body.price (price)\nPOST /pastry request.body.size (size)",
            AiCallInput.Of([Field("price"), Field("size")]));

    [Fact]
    public void TwentyLinesAtMostThenHowManyMore()
    {
        var input = AiCallInput.Of([.. Enumerable.Range(0, 25).Select(index => Field("f" + index))]);

        var lines = input.Split('\n');
        Assert.Equal(21, lines.Length);
        Assert.Equal("… and 5 more", lines[20]);
        Assert.Equal(20, AiCallInput.Of([.. Enumerable.Range(0, 20).Select(index => Field("f" + index))]).Split('\n').Length);
    }

    [Fact]
    public void TwoThousandCharactersAtMost()
    {
        var input = AiCallInput.Of([new AskedField("POST /pastry", "request.body." + new string('a', 3000), "a", "{\"type\":\"string\"}")]);

        Assert.Equal(AiCallInput.Longest, input.Length);
        Assert.EndsWith("…", input, StringComparison.Ordinal);
        var exactly = AiCallInput.Of([new AskedField("P", new string('x', 1994), "y", "{}")]);
        Assert.Equal(AiCallInput.Longest, exactly.Length);
        Assert.EndsWith("(y)", exactly, StringComparison.Ordinal);
    }

    private static AskedField Field(string name) =>
        new("POST /pastry", "request.body." + name, name, "{\"type\":\"number\",\"maximum\":9}");
}
