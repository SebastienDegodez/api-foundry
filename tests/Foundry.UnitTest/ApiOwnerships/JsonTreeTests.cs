using Foundry.Infrastructure.JsonTrees;

namespace Foundry.UnitTest.ApiOwnerships;

/// <summary>
/// The JSON answers of Microcks read as Jackson 2.21.8's <c>ObjectMapper.readTree</c> reads them. Every expected value below
/// was produced by a scratch Java program against Jackson 2.21.8 (JDK 21).
/// </summary>
public sealed class JsonTreeTests
{
    [Theory]
    [InlineData("\"true\"", true, true)]
    [InlineData("\"TRUE\"", true, false)]
    [InlineData("\" true\"", true, true)]
    [InlineData("\"false\"", false, false)]
    [InlineData("\"1\"", true, false)]
    [InlineData("1", true, true)]
    [InlineData("0", false, false)]
    [InlineData("2", true, true)]
    [InlineData("-0", false, false)]
    [InlineData("1.0", true, false)]
    [InlineData("0.0", true, false)]
    [InlineData("12345678901234567890", true, true)]
    [InlineData("null", true, false)]
    [InlineData("[]", true, false)]
    [InlineData("{}", true, false)]
    [InlineData("true", true, true)]
    [InlineData("false", false, false)]
    public void A_boolean_is_read_as_Jackson_asBoolean(string field, bool whenAbsentIsTrue, bool whenAbsentIsFalse)
    {
        var node = JsonTree.Read("{\"a\":" + field + "}").Path("a");

        Assert.Equal(whenAbsentIsTrue, node.AsBoolean(true));
        Assert.Equal(whenAbsentIsFalse, node.AsBoolean(false));
    }

    [Theory]
    [InlineData("3600", 3600)]
    [InlineData("3600.0", 3600)]
    [InlineData("3600.9", 3600)]
    [InlineData("1e3", 1000)]
    [InlineData("-1", -1)]
    [InlineData("12345678901234567890", -6101065172474983726)]
    [InlineData("100000000000000000000.0", long.MaxValue)]
    [InlineData("1e400", long.MaxValue)]
    [InlineData("true", 1)]
    [InlineData("false", 0)]
    [InlineData("null", 77)]
    [InlineData("[]", 77)]
    [InlineData("\"3600\"", 3600)]
    [InlineData("\"3600.5\"", 3600)]
    [InlineData("\"  5\"", 5)]
    [InlineData("\"+5\"", 5)]
    [InlineData("\"007\"", 7)]
    [InlineData("\"5d\"", 5)]
    [InlineData("\"1e3\"", 1000)]
    [InlineData("\".5\"", 0)]
    [InlineData("\"5.\"", 5)]
    [InlineData("\"NaN\"", 0)]
    [InlineData("\"Infinity\"", long.MaxValue)]
    [InlineData("\"-Infinity\"", long.MinValue)]
    [InlineData("\"99999999999999999999\"", 77)]
    [InlineData("\"9223372036854775808\"", 77)]
    [InlineData("\"0x10\"", 77)]
    [InlineData("\"1_0\"", 77)]
    [InlineData("\"-\"", 77)]
    [InlineData("\"\"", 77)]
    public void A_long_is_read_as_Jackson_asLong(string field, long expected) =>
        Assert.Equal(expected, JsonTree.Read("{\"a\":" + field + "}").Path("a").AsLong(77));

    [Theory]
    [InlineData("1.50", "1.5")]
    [InlineData("1e3", "1000.0")]
    [InlineData("1E2", "100.0")]
    [InlineData("12e0", "12.0")]
    [InlineData("0.1", "0.1")]
    [InlineData("1e23", "1.0E23")]
    [InlineData("10000000.0", "1.0E7")]
    [InlineData("9999999.0", "9999999.0")]
    [InlineData("0.001", "0.001")]
    [InlineData("0.0001", "1.0E-4")]
    [InlineData("1.234e-5", "1.234E-5")]
    [InlineData("123456789.123", "1.23456789123E8")]
    [InlineData("4.9e-324", "4.9E-324")]
    [InlineData("1.7976931348623157e308", "1.7976931348623157E308")]
    [InlineData("0.30000000000000004", "0.30000000000000004")]
    [InlineData("-0.0", "-0.0")]
    [InlineData("-0", "0")]
    [InlineData("0e5", "0.0")]
    [InlineData("1e400", "Infinity")]
    [InlineData("123456789012345678", "123456789012345678")]
    [InlineData("12345678901234567890", "12345678901234567890")]
    [InlineData("true", "true")]
    [InlineData("null", "null")]
    [InlineData("[1]", "")]
    [InlineData("{}", "")]
    public void A_number_is_text_as_Jackson_asText(string field, string expected) =>
        Assert.Equal(expected, JsonTree.Read("{\"a\":" + field + "}").Path("a").AsText());

    [Fact]
    public void A_missing_field_is_empty_and_a_default_replaces_a_missing_or_null_one()
    {
        var node = JsonTree.Read("{\"a\":null}");

        Assert.Equal(string.Empty, node.Path("b").AsText());
        Assert.Equal("none", node.Path("b").AsText("none"));
        Assert.Equal("none", node.Path("a").AsText("none"));
        Assert.Equal(string.Empty, JsonTree.Read("[1]").Path("a").AsText());
    }

    [Theory]
    [InlineData("")]
    [InlineData("   \n\t\r ")]
    public void A_body_without_value_is_a_missing_node(string body)
    {
        var node = JsonTree.Read(body);

        Assert.Empty(node.Elements());
        Assert.Equal("kept", node.Path("a").AsText("kept"));
    }

    [Theory]
    [InlineData("{} trailing", "")]
    [InlineData("{\"a\":1}{\"a\":2}", "1")]
    [InlineData("{\"a\":1} garbage {", "1")]
    [InlineData("{\"a\":1,\"a\":2}", "2")]
    [InlineData("{\"a\":\"\\/\"}", "/")]
    [InlineData("{\"a\":0e5}", "0.0")]
    public void The_first_value_is_read_and_a_repeated_key_keeps_its_last_value(string body, string expected) =>
        Assert.Equal(expected, JsonTree.Read(body).Path("a").AsText());

    [Theory]
    [InlineData("{\"a\":[1,2],}")]
    [InlineData("{'a':1}")]
    [InlineData("{a:1}")]
    [InlineData("[1,]")]
    [InlineData("\uFEFF{\"a\":1}")]
    [InlineData("{\"a\":01}")]
    [InlineData("{\"a\":-01}")]
    [InlineData("{\"a\":NaN}")]
    [InlineData("{\"a\":1 // c\n}")]
    [InlineData("/*c*/{\"a\":1}")]
    [InlineData("{\"a\":\"x\ty\"}")]
    [InlineData("{\"a\":+1}")]
    [InlineData("{\"a\":.5}")]
    [InlineData("{\"a\":1.}")]
    [InlineData("{\"a\":1e}")]
    [InlineData("{\"a\":1e+}")]
    [InlineData("{\"a\":-}")]
    [InlineData("{\"a\":tru}")]
    [InlineData("{\"a\":\"\\x\"}")]
    [InlineData("{\"a\":\"\\'\"}")]
    [InlineData("{\"a\":\"\\u12\"}")]
    [InlineData("{\"a\":\"\\uZZZZ\"}")]
    [InlineData("{\"a\":1 \"b\":2}")]
    [InlineData("[1 2]")]
    [InlineData("{,}")]
    [InlineData("{\"a\"}")]
    [InlineData("[,1]")]
    [InlineData("{\"a\":--1}")]
    [InlineData("\u000b{}")]
    [InlineData("{\"a\"\u00a0:1}")]
    [InlineData("1x")]
    [InlineData("1}")]
    [InlineData("truex")]
    [InlineData("true_")]
    [InlineData("nul")]
    [InlineData("-")]
    [InlineData("{\"a\":\"unfinished")]
    public void A_text_Jackson_refuses_is_refused(string body) => Assert.Throws<FormatException>(() => JsonTree.Read(body));

    [Theory]
    [InlineData("1 x")]
    [InlineData("true x")]
    [InlineData("{}x")]
    [InlineData("\"a\"x")]
    [InlineData("[1]]")]
    [InlineData("{\"a\":\"\u007f\"}")]
    public void A_first_value_followed_by_anything_is_accepted_as_Jackson_does(string body) =>
        Assert.Equal(string.Empty, JsonTree.Read(body).Path("a").AsText().Replace("\u007f", string.Empty, StringComparison.Ordinal));

    [Theory]
    [InlineData(998, true)]
    [InlineData(999, true)]
    [InlineData(1000, false)]
    public void Nesting_goes_to_1000_levels_as_in_Jackson(int inner, bool accepted)
    {
        var body = "{\"a\":" + new string('[', inner) + new string(']', inner) + "}";

        DeepStack.Run(() =>
        {
            if (accepted)
            {
                Assert.NotNull(JsonTree.Read(body));
            }
            else
            {
                Assert.Throws<FormatException>(() => JsonTree.Read(body));
            }
        });
    }

    [Fact]
    public void A_lone_surrogate_escape_is_kept_not_refused()
    {
        var name = JsonTree.Read("{\"name\":\"\\uD800\"}").Path("name").AsText();

        Assert.Equal("\uD800", name);
    }

    [Fact]
    public void An_object_is_iterated_by_its_values_like_an_array_and_a_scalar_by_nothing()
    {
        var node = JsonTree.Read("{\"a\":{\"x\":1,\"y\":2},\"b\":[3,4],\"c\":5}");

        Assert.Equal(["1", "2"], node.Path("a").Elements().Select(element => element.AsText()));
        Assert.Equal(["3", "4"], node.Path("b").Elements().Select(element => element.AsText()));
        Assert.Empty(node.Path("c").Elements());
        Assert.Empty(node.Path("c").Properties());
        Assert.Empty(node.Path("b").Properties());
        Assert.Equal(["x", "y"], node.Path("a").Properties().Select(property => property.Key));
    }
}
