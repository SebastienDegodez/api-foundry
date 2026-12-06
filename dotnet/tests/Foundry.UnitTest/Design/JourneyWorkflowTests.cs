using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Design;

/// <summary>
/// The workflow of a journey (E3.1, E3.3): its proposed sequence grounded as a scenario's steps, its id and title from
/// the operations, at most 20 steps, and its document marked with what correlates it, never a value of the traffic (§11
/// Données). Port of JourneyWorkflowTest.java: only <c>aJourneyOnlyTraceIdCorrelatesIsMarkedTraceId</c>, the three others
/// need <c>WorkflowComposer</c>, <c>WorkflowDocument</c> and the document nodes, which are not ported yet.
/// </summary>
public sealed class JourneyWorkflowTests
{
    private static readonly CorrelationRule Rule = new(CorrelationHeader.Of("x-tenant-journey"), TraceFallback.On);

    [Fact]
    public void AJourneyOnlyTraceIdCorrelatesIsMarkedTraceId()
    {
        var journey = Journey(CorrelationSource.Trace, "POST /orders", "GET /orders/{id}");

        Assert.Equal(new WorkflowMark("x-foundry-correlation", "trace_id"), WorkflowMark.Journey(journey, Rule));
    }

    private static Journey Journey(CorrelationSource source, params string[] operations) =>
        new(
            new ObservedSequence(
                new OperationSequence(operations.Select(operation => new OperationKey(operation))),
                source == CorrelationSource.Header ? new SessionTally(3, 0) : new SessionTally(0, 3)),
            new JourneyVariants([]));
}
