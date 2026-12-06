using Foundry.Infrastructure.Checks;
using Foundry.Infrastructure.OpenApi;

namespace Foundry.UnitTest.ProposalAdapters;

/// <summary>
/// A proposed YAML file read as JSON within its bounds (§11 Données): as deep as the reading limit and as many nodes as
/// its budget are read, one more is refused with a sentence, never an exception.
/// </summary>
public sealed class YamlDocumentTests
{
    [Theory]
    [InlineData("", "null")]
    [InlineData("~", "null")]
    [InlineData("Null", "null")]
    [InlineData("NULL", "null")]
    [InlineData("'null'", "\"null\"")]
    [InlineData("True", "true")]
    [InlineData("FALSE", "false")]
    [InlineData("'true'", "\"true\"")]
    [InlineData("!!str true", "\"true\"")]
    [InlineData("!!bool yes", "\"yes\"")]
    [InlineData("+3", "3")]
    [InlineData("0x1F", "31")]
    [InlineData("0o17", "15")]
    [InlineData("!!int '3'", "3")]
    [InlineData("!!int soon", "\"soon\"")]
    [InlineData("9223372036854775808", "9223372036854775808")]
    [InlineData("0x8000000000000000", "\"0x8000000000000000\"")]
    [InlineData("7.50", "7.50")]
    [InlineData("-2.5E-3", "-2.5e-3")]
    [InlineData("1e-50", "1e-50")]
    [InlineData("-0.0", "-0.0")]
    [InlineData("0.1000000000000000000000000000001", "0.1000000000000000000000000000001")]
    [InlineData("123456789012345678901234567890123", "123456789012345678901234567890123")]
    [InlineData("+.5", "0.5")]
    [InlineData("5.", "5")]
    [InlineData("007", "7")]
    [InlineData("!!int 1.5", "\"1.5\"")]
    [InlineData("!!float 3", "3")]
    [InlineData(".inf", "\".inf\"")]
    [InlineData("-.INF", "\"-.INF\"")]
    [InlineData(".NaN", "\".NaN\"")]
    [InlineData("1e400", "\"1e400\"")]
    [InlineData("Infinity", "\"Infinity\"")]
    [InlineData("NaN", "\"NaN\"")]
    public void AScalarIsReadAsTheJsonOfItsCoreSchemaType(string written, string json) =>
        Assert.Equal("{\"v\":" + json + "}", YamlDocument.Read("v: " + written + "\n").Tree!.ToJsonString());

    [Fact]
    public void JsonIsReadAsJson() =>
        Assert.Equal("""{"a":[1,1.5,true,null,"x","1"]}""", YamlDocument.Read("""{"a": [1, 1.5, true, null, "x", "1"]}""").Tree!.ToJsonString());

    [Fact]
    public void SequencesNestedToTheDepthLimitAreRead()
    {
        var deep = new string('[', ReadingLimits.Depth) + "1" + new string(']', ReadingLimits.Depth);

        Assert.Null(YamlDocument.Read(deep).Unreadable);
    }

    [Fact]
    public void TheNodesOfTheBudgetAreReadAndOneMoreIsRefused()
    {
        Assert.Null(YamlDocument.Read("[1, 2]", 3).Unreadable);
        Assert.Equal("the document expands to too many nodes", YamlDocument.Read("[1, 2]", 2).Unreadable);
    }
}
