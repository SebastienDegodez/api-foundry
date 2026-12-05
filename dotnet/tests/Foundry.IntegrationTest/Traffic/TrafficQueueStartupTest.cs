using Foundry.Api.Traffic;

namespace Foundry.IntegrationTest.Traffic;

/// <summary>
/// Foundry does not start with a span queue that holds no span (E2.1, §11 Scalabilité): the composition root builds the
/// queue when the receiver starts, and its refusal names the setting an operator changes.
/// </summary>
public sealed class TrafficQueueStartupTest
{
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void A_queue_of_no_span_stops_the_start_naming_its_setting(int spans)
    {
        var refusal = Assert.Throws<ArgumentException>(() => TrafficComposition.TrafficQueue(spans));

        Assert.Contains("foundry.traffic.queue-spans", refusal.Message, StringComparison.Ordinal);
    }
}
