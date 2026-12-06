using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.SharedKernel;

/// <summary>Same blank, strip and case rules as Java's Character.isWhitespace, String.strip and equalsIgnoreCase.</summary>
public sealed class PlainTextTests
{
    [Theory]
    [InlineData(null, true)]
    [InlineData("", true)]
    [InlineData(" \t\n\u001F\u3000", true)]
    [InlineData(" ", false)]
    [InlineData(" ", false)]
    [InlineData(" ", false)]
    [InlineData("\u0085", false)]
    [InlineData(" a ", false)]
    public void IsBlankAsJava(string? text, bool blank) => Assert.Equal(blank, PlainText.IsBlank(text));

    [Fact]
    public void StripKeepsNonBreakingSpaces() => Assert.Equal(" a ", PlainText.Strip(" \t a \u001C "));

    [Theory]
    [InlineData("Git", "GIT", true)]
    [InlineData("microcks", "MicroCKS", true)]
    [InlineData("git", "gît", false)]
    [InlineData("git", "gi", false)]
    public void EqualsIgnoringCaseAsJava(string left, string right, bool equal) =>
        Assert.Equal(equal, PlainText.EqualsIgnoringCase(left, right));

    [Fact]
    public void ASeedOfNonBreakingSpacesIsASeedAsInJava() => Assert.Equal(" ", new Seed(" ").Value);

    [Theory]
    [InlineData("", new string[0])]
    [InlineData("a", new[] { "a" })]
    [InlineData("a\n", new[] { "a" })]
    [InlineData("\n", new[] { "" })]
    [InlineData("a\r\nb\rc\n\nd", new[] { "a", "b", "c", "", "d" })]
    [InlineData("a\r\n", new[] { "a" })]
    [InlineData("a\u0085b\u2028c", new[] { "a\u0085b\u2028c" })]
    public void LinesAreCutAsJavaStringLinesDoes(string text, string[] expected) => Assert.Equal(expected, PlainText.Lines(text));

    /// <summary>Each answer is the one of <c>String.toLowerCase(Locale.ROOT)</c> on JDK 21: the word of a final sigma is the one of its word iterator.</summary>
    [Theory]
    [InlineData("\u0391\u03A3.\u0392", "\u03B1\u03C3.\u03B2")]
    [InlineData("\u0391\u03A3'\u0392", "\u03B1\u03C3'\u03B2")]
    [InlineData("\u0391\u03A3\"\u0392", "\u03B1\u03C3\"\u03B2")]
    [InlineData("\u0391\u03A3:\u0392", "\u03B1\u03C2:\u03B2")]
    [InlineData("\u0391\u03A3\u00B7\u0392", "\u03B1\u03C2\u00B7\u03B2")]
    [InlineData("\u0391\u03A3\u2019\u0392", "\u03B1\u03C2\u2019\u03B2")]
    [InlineData("\u0391\u03A3.", "\u03B1\u03C2.")]
    [InlineData("\u0391\u03A3 .\u0392", "\u03B1\u03C2 .\u03B2")]
    [InlineData("\u01C5\u03A3", "\u01C6\u03C2")]
    [InlineData("\u01C5\u03A3\u01C5", "\u01C6\u03C3\u01C6")]
    [InlineData("\u0391\u03A3\u03A3", "\u03B1\u03C3\u03C2")]
    [InlineData("\u03A3\u03A3", "\u03C3\u03C2")]
    [InlineData("\u0391\u03A3\u03A3\u0391", "\u03B1\u03C3\u03C3\u03B1")]
    [InlineData("\u0391\u03A3\u03A31", "\u03B1\u03C3\u03C21")]
    [InlineData("\u0391\u03A31", "\u03B1\u03C21")]
    [InlineData("1\u03A3", "1\u03C3")]
    [InlineData("\u0391\u03A3-\u0392", "\u03B1\u03C3-\u03B2")]
    [InlineData("\u0391\u03A3_\u0392", "\u03B1\u03C3_\u03B2")]
    [InlineData("\u0391\u03A3\u0301", "\u03B1\u03C2\u0301")]
    [InlineData("\u0391\u03A3\u0301\u0392", "\u03B1\u03C3\u0301\u03B2")]
    [InlineData("\u0391.\u03A3", "\u03B1.\u03C2")]
    [InlineData("A\u03A3.B", "a\u03C3.b")]
    [InlineData("\u0391\u03A3\u0391.\u03A3", "\u03B1\u03C3\u03B1.\u03C2")]
    public void AFinalSigmaIsFoundInItsWordAsTheJdkDoes(string text, string expected) => Assert.Equal(expected, PlainText.LowerCaseRoot(text));

    [Fact]
    public void ManySigmasAreLoweredInOnePass()
    {
        var watch = System.Diagnostics.Stopwatch.StartNew();

        var lowered = PlainText.LowerCaseRoot("A" + new string('\u03A3', 200_000));

        Assert.True(watch.Elapsed < TimeSpan.FromSeconds(5), "the lower case of 200 000 sigmas takes " + watch.Elapsed);
        Assert.Equal("a" + new string('\u03C3', 199_999) + "\u03C2", lowered);
    }
}
