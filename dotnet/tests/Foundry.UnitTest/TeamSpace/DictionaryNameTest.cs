using Foundry.Domain.TeamSpace;

namespace Foundry.UnitTest.TeamSpace;

public sealed class DictionaryNameTest
{
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Refuses_a_blank_name_with_its_reason(string text)
    {
        var refusal = Assert.Throws<ArgumentException>(() => new DictionaryName(text));

        Assert.StartsWith(DictionaryName.Unnamed, refusal.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("\u00a0")]
    [InlineData("\u2007 ")]
    [InlineData("\u0085")]
    public void ANonBreakingOrNextLineSpaceIsTextAsJavaIsBlankReadsIt(string text) =>
        Assert.Equal(text, new DictionaryName(text).Value);

    [Theory]
    [InlineData("\u001c")]
    [InlineData("\u2003\t")]
    public void AControlSeparatorOrAnEmSpaceIsBlankAsJavaIsBlankReadsIt(string text) =>
        Assert.Throws<ArgumentException>(() => new DictionaryName(text));
}
