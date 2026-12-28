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
    public void A_repeated_means_of_authentication_is_shown_once_as_last_written()
    {
        var scheme = Assert.Single(Reader.Read("""{"securitySchemes":{"a":{"mtlsSecurityScheme":{}},"a":{"httpAuthSecurityScheme":{"scheme":"Bearer"}}}}""").Schemes);
        Assert.Equal(("a", AgentSchemeKind.Http), (scheme.Name, scheme.Kind));
    }

    /// <summary>Writing the place of each field of such a card once took gigabytes at each reading of the page.</summary>
    [Fact]
    public void A_long_name_over_thousands_of_fields_costs_no_more_than_the_file()
    {
        var card = Reader.Read("{\"securitySchemes\":{\"" + new string('a', 50_000) + "\":{" + string.Join(',', Enumerable.Repeat("\"b\":1", 10_000)) + "}}}");
        var before = GC.GetAllocatedBytesForCurrentThread();

        var scheme = Assert.Single(card.Schemes);
        Assert.Equal((AgentSchemeKind.Unknown, string.Empty), (scheme.Kind, scheme.Detail));

        Assert.InRange(GC.GetAllocatedBytesForCurrentThread() - before, 0, 10_000_000);
    }

    [Fact]
    public void A_card_too_deep_to_read_is_not_JSON() => Assert.Equal(CardExpectation.Json, Assert.Single(Reader.Read(new string('[', 5000)).Faults()).Expected);
}
