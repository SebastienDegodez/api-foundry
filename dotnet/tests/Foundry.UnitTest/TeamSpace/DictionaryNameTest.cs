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
}
