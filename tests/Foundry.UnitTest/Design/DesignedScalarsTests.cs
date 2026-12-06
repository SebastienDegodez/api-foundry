using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Design;

/// <summary>
/// The scalar values of a designed example, read as those of a named example of the contract (E3.8): parameters by name,
/// success body by JSON pointer. Port of DesignedScalarsTest.java.
/// </summary>
public sealed class DesignedScalarsTests
{
    [Fact]
    public void ReadsTheParametersByNameAndTheBodyByPointerObjectsOnly()
    {
        var parameters = new Dictionary<string, ExampleValue> { ["orderId"] = new("\"ORD-1\"") };
        var nested = string.Concat(Enumerable.Repeat("{\"a\":", DesignedScalars.Deepest + 1)) + "1"
            + string.Concat(Enumerable.Repeat("}", DesignedScalars.Deepest + 1));

        var scalars = DesignedScalars.Of(ExampleOf(
            parameters,
            "{\"id\":\"ORD-1\",\"a/b~\":{\"c\":true},\"items\":[1,2],\"total\":12.5,\"q\\\"t\":\"x\",\"deep\":" + nested + "}"));

        Assert.Equal("read", scalars.Name);
        Assert.Equal([KeyValuePair.Create("orderId", "ORD-1")], scalars.Scalars.Parameters.ToArray());
        Assert.Equal("ORD-1", scalars.Scalars.Body["/id"]);
        Assert.Equal("true", scalars.Scalars.Body["/a~1b~0/c"]);
        Assert.Equal("12.5", scalars.Scalars.Body["/total"]);
        Assert.Equal("x", scalars.Scalars.Body["/q\"t"]);
        Assert.False(scalars.Scalars.Body.ContainsKey("/items"));
        Assert.Equal(4, scalars.Scalars.Body.Count);
    }

    [Theory]
    [InlineData(15, true)]
    [InlineData(16, false)]
    public void ObjectsAreFollowedDownToTheSixteenthLevelOnly(int levels, bool read)
    {
        var nested = string.Concat(Enumerable.Repeat("{\"a\":", levels)) + "1" + string.Concat(Enumerable.Repeat("}", levels));

        var scalars = DesignedScalars.Of(ExampleOf(new Dictionary<string, ExampleValue>(), "{\"deep\":" + nested + "}"));

        Assert.Equal(read, scalars.Scalars.Body.ContainsKey("/deep" + string.Concat(Enumerable.Repeat("/a", levels))));
    }

    [Fact]
    public void ABackslashInAMemberNameIsOneBackslashOfItsPointer()
    {
        var scalars = DesignedScalars.Of(ExampleOf(new Dictionary<string, ExampleValue>(), "{\"p\\\\q\":1}"));

        Assert.Equal("1", scalars.Scalars.Body["/p\\q"]);
    }

    [Fact]
    public void ABodyThatIsAnArrayOfTextHoldsNoScalar()
    {
        Assert.Empty(DesignedScalars.Of(ExampleOf(new Dictionary<string, ExampleValue>(), "[\"a\",\"b\"]")).Scalars.Body);
    }

    [Fact]
    public void AResponseWithoutBodyHoldsNoScalar()
    {
        var empty = new Example(
            new ExampleKey(new OperationKey("DELETE /orders"), new ExampleName("gone")),
            ExampleLabel.Of(Technique.Arazzo),
            new ExampleExchange(
                new ExampleRequest(new ExampleParameters(new Dictionary<string, ExampleValue>()), null),
                new ExampleResponse("204", null)));

        Assert.Empty(DesignedScalars.Of(empty).Scalars.Body);
    }

    private static Example ExampleOf(IReadOnlyDictionary<string, ExampleValue> parameters, string body) =>
        new(
            new ExampleKey(new OperationKey("GET /orders/{orderId}"), new ExampleName("read")),
            ExampleLabel.Of(Technique.Arazzo),
            new ExampleExchange(
                new ExampleRequest(new ExampleParameters(parameters), null),
                new ExampleResponse("200", new Payload(new MediaType("application/json"), new ExampleValue(body)))));
}
