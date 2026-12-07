using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.SharedKernel;

/// <summary>How <see cref="PlainText"/> cuts a text into lines.</summary>
public sealed class PlainTextTests
{
    [Theory]
    [InlineData("", new string[0])]
    [InlineData("a", new[] { "a" })]
    [InlineData("a\n", new[] { "a" })]
    [InlineData("\n", new[] { "" })]
    [InlineData("a\r\nb\rc\n\nd", new[] { "a", "b", "c", "", "d" })]
    [InlineData("a\r\n", new[] { "a" })]
    [InlineData("a\u0085b\u2028c", new[] { "a\u0085b\u2028c" })]
    public void LinesAreCutAtEveryLineBreak(string text, string[] expected) => Assert.Equal(expected, PlainText.Lines(text));
}
