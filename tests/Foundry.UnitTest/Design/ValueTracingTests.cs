using Foundry.Domain.Design;

namespace Foundry.UnitTest.Design;

/// <summary>Where a value sits in an example, which request value a response field reuses, and what a technique replaces (E1.8).</summary>
public sealed class ValueTracingTests
{
    private static readonly ValueOrigin TechniqueOrigin = new(ValueRank.Technique, "technique");

    [Fact]
    public void ATechniqueThatReplacesTheFirstTracedValueReplacesItWithoutLeavingTheOldOne()
    {
        var recorder = new ValueRecorder();
        var path = ValuePath.RequestBody().Property("price");
        recorder.Record(path, new ResolvedValue(new ExampleValue("1"), ValueOrigin.Contract()));

        recorder.Replace(path, new ResolvedValue(new ExampleValue("2"), TechniqueOrigin));

        Assert.Equal([new ValueTrace(path, new ExampleValue("2"), TechniqueOrigin)], recorder.Traces().Values);
    }

    [Fact]
    public void AValueNoOneRecordedIsTracedAfterTheOthersWhenATechniqueSetsIt()
    {
        var recorder = new ValueRecorder();
        var name = ValuePath.RequestBody().Property("name");
        var price = ValuePath.RequestBody().Property("price");
        recorder.Record(name, new ResolvedValue(new ExampleValue("\"x\""), ValueOrigin.Contract()));

        recorder.Replace(price, new ResolvedValue(new ExampleValue("2"), TechniqueOrigin));

        Assert.Equal([name, price], recorder.Traces().Values.Select(trace => trace.Path));
    }

    [Fact]
    public void ARootPropertyOfTheResponseReusesTheRequestBodyThenTheRequestParameterOfItsName() =>
        Assert.Equal(
            [ValuePath.RequestBody().Property("email"), ValuePath.Parameter("email")],
            ValuePath.ResponseBody().Property("email").RequestCounterparts());

    [Theory]
    [InlineData("response.body.customer.email", "request.body.customer.email")]
    [InlineData("response.body.items[0]", "request.body.items[0]")]
    public void ANestedFieldOfTheResponseReusesOnlyTheRequestBodyFieldAtTheSamePath(string response, string request) =>
        Assert.Equal([new ValuePath(request)], new ValuePath(response).RequestCounterparts());

    [Fact]
    public void AValueOutsideTheResponseBodyReusesNothing() =>
        Assert.Empty(ValuePath.Parameter("email").RequestCounterparts());
}
