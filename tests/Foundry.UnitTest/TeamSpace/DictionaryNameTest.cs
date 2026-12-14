using Foundry.Domain.TeamContext;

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
    [InlineData("\u0085")]
    [InlineData("\u2003\t")]
    public void AnyUnicodeWhiteSpaceIsBlank(string text) =>
        Assert.Throws<ArgumentException>(() => new DictionaryName(text));
}
