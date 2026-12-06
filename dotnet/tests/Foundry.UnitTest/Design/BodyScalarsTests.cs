using Foundry.Domain.Design;

namespace Foundry.UnitTest.Design;

/// <summary>The scalars of an observed JSON body and their field (E4.7): bounded, never failing on what the traffic sends. Port of BodyScalarsTest.java.</summary>
public sealed class BodyScalarsTests
{
    [Fact]
    public void ReadsEveryScalarWithItsDottedFieldWithoutArrayIndexes() =>
        Assert.Equal(
            [
                Value("order.status", "SHIPPED"), Value("order.total", "12.50"), Value("order.paid", "true"),
                Value("order.lines.sku", "A-1"), Value("order.lines.sku", "B-2"), Value("order.lines.quantity", "-3"),
                Value("tags", "new"), Value("ratio", "1e5"),
            ],
            BodyScalars.Of("{\"order\":{\"status\":\"SHIPPED\",\"total\":12.50,\"paid\":true,\"note\":null,"
                + "\"lines\":[{\"sku\":\"A-1\"},{\"sku\":\"B-2\",\"quantity\":-3}]},\"tags\":[\"new\"],"
                + "\"ratio\":1e5,\"empty\":{}}"));

    [Fact]
    public void ReadsTheObjectsOfARootArrayAndDecodesEscapes() =>
        Assert.Equal(
            [Value("status", "PAID"), Value("name", "Éclair \"choco\"")],
            BodyScalars.Of(" [{\"status\":\"PAID\"},{\"name\":\"\\u00c9clair \\\"choco\\\"\"}] "));

    [Theory]
    [InlineData("\"SHIPPED\"")]
    [InlineData("hello")]
    [InlineData("")]
    [InlineData("{\"a\": abc}")]
    [InlineData("{\"a\":\"\\uZZZZ\"}")]
    [InlineData("{\"a\":\"open")]
    public void ReadsNothingOfABodyThatIsNotAJsonObjectOrArray(string body) => Assert.Empty(BodyScalars.Of(body));

    [Fact]
    public void SkipsAFieldOrAValueOutOfShape() =>
        Assert.Equal([Value("b", "kept")], BodyScalars.Of("{\"a/b\":\"x\",\"c d\":\"y\",\"b\":\"kept\",\"e\":\"\"}"));

    [Fact]
    public void ReadsNoBodyOverItsLimit() =>
        Assert.Empty(BodyScalars.Of("{\"a\":\"" + new string('x', BodyReader.Longest) + "\"}"));

    [Fact]
    public void ReadsNoValueNestedBeyondItsDepth()
    {
        string deepest = string.Concat(Enumerable.Repeat("{\"a\":", BodyScalars.Deepest)) + "\"kept\"" + new string('}', BodyScalars.Deepest);
        string deeper = string.Concat(Enumerable.Repeat("{\"a\":", BodyScalars.Deepest + 1)) + "\"lost\"" + new string('}', BodyScalars.Deepest + 1);
        Assert.Single(BodyScalars.Of(deepest));
        Assert.Empty(BodyScalars.Of(deeper));
    }

    [Fact]
    public void ReadsAtMostItsNumberOfScalars()
    {
        string many = "{\"codes\":[" + string.Join(",", Enumerable.Range(0, BodyScalars.Most + 5).Select(index => "\"" + index + "\"")) + "]}";
        var read = BodyScalars.Of(many);
        Assert.Equal(BodyScalars.Most, read.Count);
        Assert.Equal(Value("codes", (BodyScalars.Most - 1).ToString(System.Globalization.CultureInfo.InvariantCulture)), read[^1]);
    }

    private static TrafficValue Value(string field, string value) => new(field, value);
}
