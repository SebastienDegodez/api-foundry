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
}
