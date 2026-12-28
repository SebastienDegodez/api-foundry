using Foundry.Domain.Catalogue;
using Foundry.Infrastructure.Catalogue;

namespace Foundry.UnitTest.AgentCards;

/// <summary>What the strict JSON of a card may still hold that no team means, and that must not stop a pass.</summary>
public sealed class AgentCardReaderTest
{
    private static readonly AgentCardReader Reader = new();

    [Theory]
    [InlineData("", "1")]
    [InlineData("{}\n{}", "2")]
    [InlineData("{\n// a comment\n}", "2")]
    public void What_is_not_one_JSON_value_says_the_line(string written, string line) =>
        Assert.Equal([new CardFault(line, CardExpectation.Json)], Reader.Read(written).Faults());

    [Fact]
    public void Half_a_character_is_shown_as_it_is_escaped_and_names_no_field() => Assert.Equal(@"\ud800", Reader.Read(@"{""\udc00"":1,""name"":""\ud800""}").Name);

    [Fact]
    public void A_repeated_field_keeps_its_last_value() => Assert.Equal("b", Reader.Read("""{"name":"a","name":"b"}""").Name);

    [Fact]
    public void A_card_too_deep_to_read_is_not_JSON() => Assert.Equal(CardExpectation.Json, Assert.Single(Reader.Read(new string('[', 5000)).Faults()).Expected);
}
