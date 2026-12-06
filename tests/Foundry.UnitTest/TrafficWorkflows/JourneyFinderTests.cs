using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.UnitTest.ScenarioWorkflows;

namespace Foundry.UnitTest.TrafficWorkflows;

/// <summary>
/// The branches of <see cref="JourneyFinder"/> traffic-workflows.feature leaves open: the trace refused without fallback,
/// a call of no operation, an unreadable header value, single-step sessions, ranking and the bounds on calls, sessions and
/// variants.
/// </summary>
public sealed class JourneyFinderTests
{
    private static readonly CorrelationRule Fallback = new(CorrelationHeader.Of(""), TraceFallback.On);
    private static readonly CorrelationRule HeaderOnly = new(CorrelationHeader.Of(""), TraceFallback.Off);
    private static readonly string[] PlaceAndPay = ["POST /orders", "POST /orders/{id}/payments", "GET /orders/{id}"];

    private readonly List<CorrelatedCall> calls = [];

    [Fact]
    public void WithoutFallbackTheTraceCorrelatesNothing()
    {
        Sessions("t", 0, 2, ["POST /orders", "GET /orders/{id}"]);

        var journeys = JourneyFinder.Find(Operations(), HeaderOnly, calls);

        Assert.Empty(journeys.Items);
        Assert.Equal([new WorkflowOmission("uncorrelated", 4)], journeys.Omissions.Omissions);
    }

    [Fact]
    public void TheHeaderSequenceIsProposedBeforeOneMoreSessionsFollowByTraceAlone()
    {
        Sessions("t", 0, 3, PlaceAndPay);
        Sessions("h", 3, 1, ["POST /orders", "GET /orders/{id}"]);
        Sessions("t", 4, 1, ["POST /orders", "GET /orders/{id}"]);

        var journey = JourneyFinder.Find(Operations(), Fallback, calls).Items[0];

        Assert.Equal(["POST /orders", "GET /orders/{id}"], Names(journey.Proposed));
        Assert.Equal(new SessionTally(1, 1), journey.Proposed.Tally);
        Assert.Equal([new SessionTally(0, 3)], journey.Variants.Variants.Select(variant => variant.Tally));
    }

    [Fact]
    public void AmongSequencesAsManyHeaderSessionsFollowTheOneMostSessionsFollowIsProposed()
    {
        Sessions("h", 0, 1, PlaceAndPay);
        Sessions("h", 1, 1, ["POST /orders", "GET /orders/{id}"]);
        Sessions("t", 2, 2, ["POST /orders", "GET /orders/{id}"]);

        var journey = JourneyFinder.Find(Operations(), Fallback, calls).Items[0];

        Assert.Equal(["POST /orders", "GET /orders/{id}"], Names(journey.Proposed));
        Assert.Equal(new SessionTally(1, 2), journey.Proposed.Tally);
    }

    [Fact]
    public void VariantsAreListedMostSessionsFirstThenFirstObservedAndJourneysByTheirFirstOperation()
    {
        Sessions("h", 0, 1, ["POST /orders", "GET /orders/{id}", "DELETE /orders/{id}"]);
        Sessions("h", 1, 1, ["POST /orders", "GET /orders/{id}"]);
        Sessions("h", 2, 3, PlaceAndPay);
        Sessions("h", 5, 2, ["POST /orders", "DELETE /orders/{id}"]);
        Sessions("h", 7, 1, ["GET /orders/{id}", "DELETE /orders/{id}"]);

        var journeys = JourneyFinder.Find(Operations(), Fallback, calls).Items;

        Assert.Equal(PlaceAndPay, Names(journeys[0].Proposed));
        Assert.Equal(
            ["POST /orders,DELETE /orders/{id}=2", "POST /orders,GET /orders/{id},DELETE /orders/{id}=1", "POST /orders,GET /orders/{id}=1"],
            journeys[0].Variants.Variants.Select(variant => string.Join(",", Names(variant)) + "=" + variant.Tally.Sessions()));
        Assert.Equal(["POST /orders", "GET /orders/{id}"], journeys.Select(journey => journey.Proposed.Steps.First().Value));
    }

    [Fact]
    public void RepeatedCallsAreOneStepAndOtherCallsAreSkippedOrUncorrelated()
    {
        Call("h", 1, "POST /orders");
        Call("h", 1, "POST /orders");
        calls.Add(new CorrelatedCall(new CallTarget("GET", "/health"), new CallMarks("journey-1", null)));
        calls.Add(new CorrelatedCall(new CallTarget("GET", "/orders/A"), new CallMarks(new string('x', 257), null)));
        calls.Add(new CorrelatedCall(new CallTarget("GET", "/orders/A"), new CallMarks("  ", null)));
        Call("h", 1, "GET /orders/{id}");
        Call("h", 2, "POST /orders");

        var journeys = JourneyFinder.Find(Operations(), Fallback, calls);

        Assert.Equal(["POST /orders", "GET /orders/{id}"], Names(journeys.Items[0].Proposed));
        Assert.Equal([new WorkflowOmission("uncorrelated", 2), new WorkflowOmission("single", 1)], journeys.Omissions.Omissions);
    }

    [Fact]
    public void AtMostAThousandSessionsAndTheTenThousandMostRecentCallsAreRead()
    {
        for (var index = 0; index < JourneyFinder.MostSessions + 2; index++)
        {
            Call("h", index, "POST /orders");
        }

        Call("h", 0, "GET /orders/{id}");
        Call("h", JourneyFinder.MostSessions + 1, "GET /orders/{id}");

        var journeys = JourneyFinder.Find(Operations(), Fallback, calls);
        Assert.Equal(1, journeys.Items[0].Proposed.Tally.Sessions());
        Assert.Equal(
            [new WorkflowOmission("single", JourneyFinder.MostSessions - 1), new WorkflowOmission("session", 3)],
            journeys.Omissions.Omissions);

        calls.Clear();
        Call("h", 1, "GET /orders/{id}");
        for (var index = 0; index < JourneyFinder.MostCalls; index++)
        {
            Call("h", 1, "POST /orders");
        }

        Assert.Equal(
            [new WorkflowOmission("call", 1), new WorkflowOmission("single", 1)],
            JourneyFinder.Find(Operations(), Fallback, calls).Omissions.Omissions);
    }

    [Fact]
    public void AtMostTenVariantsAreListedTheOthersCounted()
    {
        for (var index = 0; index < JourneyFinder.MostVariants + 3; index++)
        {
            Call("h", index, "POST /orders");
            foreach (var _ in Enumerable.Range(0, index + 1))
            {
                Call("h", index, "GET /orders/{id}");
                Call("h", index, "DELETE /orders/{id}");
            }
        }

        var journeys = JourneyFinder.Find(Operations(), Fallback, calls);

        Assert.Equal(JourneyFinder.MostVariants, journeys.Items[0].Variants.Variants.Count);
        Assert.Equal([new WorkflowOmission("variant", 2)], journeys.Omissions.Omissions);
    }

    /// <summary>That many sessions numbered from <paramref name="first"/>, their calls interleaved: by header (<c>h</c>) or trace alone (<c>t</c>).</summary>
    private void Sessions(string kind, int first, int count, IReadOnlyList<string> operations)
    {
        foreach (var operation in operations)
        {
            foreach (var session in Enumerable.Range(first, count))
            {
                Call(kind, session, operation);
            }
        }
    }

    private void Call(string kind, int session, string operation)
    {
        var line = operation.Split(' ', 2);
        var header = kind == "h" ? "journey-" + session : null;
        var trace = kind == "t" ? "trace-" + session : "trace-" + session + "-" + calls.Count;
        calls.Add(new CorrelatedCall(new CallTarget(line[0], line[1].Replace("{id}", "ORD-" + session, StringComparison.Ordinal)), new CallMarks(header, trace)));
    }

    private static List<string> Names(ObservedSequence sequence) => [.. sequence.Steps.Operations.Select(operation => operation.Value)];

    private static WorkflowOperations Operations()
    {
        var contract = new OrderApiWorkflowContract();
        foreach (var operation in new[] { "POST /orders", "POST /orders/{id}/payments", "GET /orders/{id}", "DELETE /orders/{id}" })
        {
            contract.Operation(operation, operation.Replace(" ", string.Empty, StringComparison.Ordinal), 200, [], string.Empty);
        }

        return contract.Contract().Operations;
    }
}
