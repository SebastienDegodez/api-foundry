using Foundry.Domain.Design;

namespace Foundry.UnitTest.Design;

/// <summary>
/// Foundry's own strict, bounded JSON reader of observed bodies (§11 Données): each value is written back as its shape,
/// <c>{a:integer}</c>, so that a test reads what was understood; an unreadable body is <c>unreadable</c>. Port of
/// BodyReaderTest.java.
/// </summary>
public sealed class BodyReaderTests
{
    [Theory]
    [InlineData("0", "integer")]
    [InlineData("-0", "integer")]
    [InlineData("42", "integer")]
    [InlineData("-17", "integer")]
    [InlineData("1.5", "number")]
    [InlineData("-0.25", "number")]
    [InlineData("1e5", "number")]
    [InlineData("1E+5", "number")]
    [InlineData("2e-3", "number")]
    [InlineData("1e99999999999", "number")]
    [InlineData("true", "boolean")]
    [InlineData("false", "boolean")]
    [InlineData("null", "null")]
    [InlineData("\"text\"", "string")]
    [InlineData("\"***\"", "masked")]
    [InlineData("\"REDACTED\"", "masked")]
    [InlineData("\"XXX\"", "string")]
    [InlineData(" \t\n\r 7 \r\n", "integer")]
    [InlineData("{}", "{}")]
    [InlineData("[]", "[]")]
    [InlineData("{\"a\" : 1 , \"b\":[true,null]}", "{a:integer,b:[boolean,null]}")]
    [InlineData("[ {\"a\":\"x\"} , 2 ]", "[{a:string},integer]")]
    public void ReadsEachKindByItsCharacters(string body, string shape) => Assert.Equal(shape, Shape(body));

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("{")]
    [InlineData("}")]
    [InlineData("[")]
    [InlineData("[1,]")]
    [InlineData("{\"a\":1,}")]
    [InlineData("{\"a\" 1}")]
    [InlineData("{a:1}")]
    [InlineData("{1:2}")]
    [InlineData("{\"a\":}")]
    [InlineData("01")]
    [InlineData("1.")]
    [InlineData(".5")]
    [InlineData("-")]
    [InlineData("+1")]
    [InlineData("1e")]
    [InlineData("1e+")]
    [InlineData("--1")]
    [InlineData("0x10")]
    [InlineData("tru")]
    [InlineData("nul")]
    [InlineData("falsy")]
    [InlineData("\"open")]
    [InlineData("\"\\x\"")]
    [InlineData("\"\\u12G4\"")]
    [InlineData("\"\\u\u0661\u0662\u0663\u0664\"")]
    [InlineData("\"\\u12\"")]
    [InlineData("{} x")]
    [InlineData("[1] [2]")]
    [InlineData("\"a\tb\"")]
    [InlineData("\"\u0001\"")]
    [InlineData("NaN")]
    [InlineData("Infinity")]
    [InlineData("[1 2]")]
    [InlineData("{\"a\":1 \"b\":2}")]
    public void AnInvalidBodyIsUnreadable(string body) => Assert.Equal("unreadable", Shape(body));

    [Fact]
    public void EscapesAreDecodedInNames() =>
        Assert.Equal("{ab:integer,\"/\\\b\f\n\r\t:integer}", Shape("{\"a\\u0062\":1,\"\\\"\\/\\\\\\b\\f\\n\\r\\t\":2}"));

    [Fact]
    public void ALongStringIsNeverReadAsMasked()
    {
        Assert.Equal("string", Shape("\"" + new string('*', MaskedText.Longest + 1) + "\""));
        Assert.Equal("masked", Shape("\"" + new string('*', MaskedText.Longest) + "\""));
    }

    [Fact]
    public void ARepeatedNameKeepsItsFirstValue() => Assert.Equal("{a:integer,b:string}", Shape("{\"a\":1,\"b\":\"x\",\"a\":\"y\"}"));

    [Fact]
    public void ANameLongerThanTheLimitIsSkipped()
    {
        string kept = new('k', BodyReader.LongestName);
        string skipped = new('s', BodyReader.LongestName + 1);
        Assert.Equal("{" + kept + ":integer}", Shape("{\"" + kept + "\":1,\"" + skipped + "\":2}"));
    }

    [Fact]
    public void ABodyLongerThanTheLimitIsUnreadable()
    {
        string longest = "\"" + new string('a', BodyReader.Longest - 2) + "\"";
        Assert.Equal("string", Shape(longest));
        Assert.Equal("unreadable", Shape(longest + " "));
    }

    [Fact]
    public void ValuesNestedTooDeepGiveTheirKindTheirContentUnread()
    {
        string opening = new('[', BodyReader.Deepest);
        string closing = new(']', BodyReader.Deepest);
        Assert.Equal(opening + "{object}" + closing, Shape(opening + "{\"a\":\"]}\"}" + closing));
        Assert.Equal(opening + "array" + closing, Shape(new string('[', 200) + new string(']', 200)));
    }

    [Fact]
    public void AnUnclosedDeepValueIsUnreadable()
    {
        Assert.Equal("unreadable", Shape(new string('[', 200)));
        Assert.Equal("unreadable", Shape(new string('[', BodyReader.Deepest) + "[\"]" + new string(']', BodyReader.Deepest)));
    }

    /// <summary>The shape of a body as read: kinds, objects <c>{name:shape}</c>, arrays <c>[shape]</c>.</summary>
    internal static string Shape(string body) => BodyReader.Read(body) is { } value ? Shape(value) : "unreadable";

    private static string Shape(IBodyValue value) => value switch
    {
        BodyObject observed => Members(observed),
        BodyArray array => "[" + string.Join(",", array.Elements.Select(Shape)) + "]",
        _ => value.Kind == ObservedKind.Object ? "{object}" : value.Kind.Type(),
    };

    private static string Members(BodyObject observed)
    {
        var members = new List<string>();
        observed.Members.ForEach((name, value) => members.Add(name + ":" + Shape(value)));
        return "{" + string.Join(",", members) + "}";
    }
}
