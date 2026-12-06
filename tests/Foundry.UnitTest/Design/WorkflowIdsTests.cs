using Foundry.Domain.Design;

namespace Foundry.UnitTest.Design;

/// <summary>
/// The ids of the workflows of one request (E3.3): a journey's starts with <c>traffic-</c>, which no scenario or
/// lifecycle takes, so no two workflows share a file; a long name is cut before its rank, never the rank itself. Port
/// of WorkflowIdsTest.java.
/// </summary>
public sealed class WorkflowIdsTests
{
    [Fact]
    public void AScenarioNeverTakesTheIdOfAJourney()
    {
        var ids = new WorkflowIds([], "workflow");

        var journey = ids.Journey("createOrder");
        var scenario = new WorkflowIds([], "workflow").Next("Traffic createOrder");

        Assert.Equal(["traffic-createorder", "traffic_createorder"], [journey.Value, scenario.Value]);
        Assert.NotEqual(journey, scenario);
    }

    [Fact]
    public void AScenarioThatWouldBeNamedLikeAJourneyStaysApartWithinOneRequestToo()
    {
        var ids = new WorkflowIds([], "workflow");

        Assert.Equal(
            ["traffic-createorder", "traffic_createorder", "createorder-journey"],
            new[] { ids.Journey("createOrder"), ids.Next("traffic-createOrder"), ids.Next("createOrder journey") }
                .Select(id => id.Value));
    }

    [Theory]
    [InlineData(57)]
    [InlineData(63)]
    [InlineData(64)]
    public void ALongOperationIdIsCutBeforeThePrefixAndTheRankAreKept(int length)
    {
        var operationId = "createOrder" + new string('X', length - "createOrder".Length);
        var ids = new WorkflowIds([], "workflow");

        var first = ids.Journey(operationId).Value;
        var second = ids.Journey(operationId).Value;

        var kept = operationId.ToLowerInvariant();
        Assert.Equal(["traffic-" + kept[..56], "traffic-" + kept[..54] + "-2"], [first, second]);
        Assert.Equal([64, 64], [first.Length, second.Length]);
    }

    [Fact]
    public void ACutNeverEndsOnAHyphen()
    {
        var ids = new WorkflowIds([], "workflow");

        Assert.Equal("traffic-" + new string('a', 55), ids.Journey(new string('a', 55) + "-b").Value);
    }

    [Fact]
    public void ANameWithoutLettersTakesTheUnnamedNameAndATakenIdItsRank()
    {
        var ids = new WorkflowIds(["lifecycle"], "lifecycle");

        Assert.Equal(["lifecycle-2", "traffic-lifecycle"], [ids.Next("!!").Value, ids.Journey("é").Value]);
    }
}
