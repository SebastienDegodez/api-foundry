using System.Diagnostics;
using Foundry.Application.Traffic;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.Traffic;
using static Foundry.IntegrationTest.Traffic.OtlpExports;

namespace Foundry.IntegrationTest.Traffic;

/// <summary>
/// A full queue between reception and keeping (E2.1, NFR-004; FR-201, AC-02): the replica's queue holds its 4 096 spans
/// (its default <c>foundry.traffic.queue-spans</c>), so a Collector's export is refused at once, 429 with
/// <c>Retry-After: 1</c> over HTTP, <c>UNAVAILABLE</c> with a <c>RetryInfo</c> of 1 s over gRPC, quickly, so that it never
/// waits on Foundry; once the queue is emptied, the same export is received (Java: <c>TrafficQueueFullIT</c>).
/// </summary>
[Collection(OtlpReceiverTests.Name)]
public sealed class TrafficQueueFullTest(OtlpHost host)
{
    private const int Capacity = 4_096;
    private const int Answers = 20;
    private static readonly TimeSpan Fast = TimeSpan.FromMilliseconds(50);

    // AC-02 — Saturation signalée à l'émetteur (FR-201, NFR-004)
    [Fact]
    public async Task AC02_a_full_queue_refuses_quickly_with_a_retry_delay_and_the_same_export_is_received_once_it_is_emptied()
    {
        var session = Session();
        await FillAsync();
        try
        {
            List<TimeSpan> answered = [];
            for (var index = 0; index < Answers; index++)
            {
                var start = Stopwatch.GetTimestamp();
                var http = await ExportAsync(host, PaymentsToken, session);
                answered.Add(Stopwatch.GetElapsedTime(start));
                Assert.Equal((429, "1"), ((int)http.StatusCode, RetryAfter(http)));

                start = Stopwatch.GetTimestamp();
                var grpc = await GrpcExports.ExportAsync(host.Receiver.GrpcPort, PaymentsToken, GrpcExports.Framed(session));
                answered.Add(Stopwatch.GetElapsedTime(start));
                Assert.Equal(GrpcExports.Unavailable, grpc.GrpcStatus);
                // RetryInfo { retry_delay: Duration { seconds: 1 } }
                Assert.True(GrpcExports.Contains(grpc.Details!, [0x0A, 0x02, 0x08, 0x01]), Convert.ToHexString(grpc.Details!));
            }

            answered.Sort();
            var percentile95 = answered[answered.Count * 95 / 100];
            Assert.True(percentile95 < Fast, $"p95 of the refusals: {percentile95}");
        }
        finally
        {
            Empty();
        }

        Assert.Equal(200, (int)(await ExportAsync(host, PaymentsToken, session)).StatusCode);
    }

    /// <summary>Fills the queue with one export of claims-team's database spans, ignored when kept, once the receiver kept what it had queued.</summary>
    private async Task FillAsync()
    {
        var deadline = DateTimeOffset.UtcNow.AddSeconds(10);
        var full = new QueuedTraces(new TeamSpaceId("claims-team"), new Spans(Enumerable.Repeat(
            new Span(SpanKind.Client, new SpanAttributes([new("db.system.name", "postgresql")])), Capacity)));
        await KeptAsync(host);
        var queue = host.Service<ITrafficQueue>();
        while (!queue.Offer(full))
        {
            Assert.True(DateTimeOffset.UtcNow < deadline, "the queue never emptied");
            await Task.Delay(50, TestContext.Current.CancellationToken);
        }
    }

    private void Empty()
    {
        var keep = host.Service<KeepQueuedTracesUseCase>();
        while (keep.Keep() is not null)
        {
            Thread.SpinWait(1);
        }
    }
}
