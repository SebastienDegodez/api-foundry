using static Foundry.IntegrationTest.Traffic.OtlpClockHost;
using static Foundry.IntegrationTest.Traffic.OtlpExports;

namespace Foundry.IntegrationTest.Traffic;

/// <summary>
/// What the OTLP receiver does as time passes, on a clock the test moves (E2.1, §11 Innocuité, §11 Données;
/// <see cref="OtlpClockHost"/>): a connection that brings no request is closed once the read timeout passes, counted from
/// its opening or from its last answer, never while one of its requests is read; the pass every ten minutes forgets the
/// traffic the retention of its team space no longer keeps. Connections past the bound are closed as soon as accepted.
/// </summary>
public sealed class ReceptionClockApiTest(OtlpClockHost host) : IClassFixture<OtlpClockHost>
{
    private static readonly TimeSpan JustBefore = ReadTimeout - TimeSpan.FromSeconds(1);
    private static readonly TimeSpan JustAfter = ReadTimeout + TimeSpan.FromSeconds(1);

    private int Port => host.Receiver.Port;

    // M2: from its opening
    [Fact]
    public async Task A_connection_that_brings_no_request_is_closed_once_the_read_timeout_passes_and_not_before()
    {
        await AwaitConnectionsAsync(0);
        var expired = host.Receiver.ExpiredConnections();
        var deadlines = host.Clock.Scheduled();
        using var idle = Idle(Port);
        await AwaitScheduledAsync(deadlines + 1);

        host.Move(JustBefore);
        Assert.Equal(expired, host.Receiver.ExpiredConnections());
        host.Move(TimeSpan.FromSeconds(2));
        Assert.Equal(expired + 1, host.Receiver.ExpiredConnections());
        Assert.True(ClosedWithin(idle, 10_000));
    }

    // M2: kept alive, from its last answer
    [Fact]
    public async Task A_kept_alive_connection_is_closed_once_the_read_timeout_passes_after_its_answer()
    {
        await AwaitConnectionsAsync(0);
        var expired = host.Receiver.ExpiredConnections();
        var deadlines = host.Clock.Scheduled();

        using var kept = Exported(Port, PaymentsToken, Session(), out var head);
        Assert.StartsWith("HTTP/1.1 200 OK", head, StringComparison.Ordinal);
        await AwaitScheduledAsync(deadlines + 1);

        host.Move(JustAfter);
        Assert.Equal(expired + 1, host.Receiver.ExpiredConnections());
        Assert.True(ClosedWithin(kept, 10_000));
    }

    // M2, HTTP/2: the calls of one connection are read side by side; the read timeout waits until the last is answered
    [Fact]
    public async Task A_grpc_connection_is_not_closed_while_one_of_its_calls_is_read_and_is_once_all_are_answered()
    {
        await AwaitConnectionsAsync(0);
        var session = Session();
        var expired = host.Receiver.ExpiredConnections();
        using var client = GrpcExports.Client();
        var held = new HeldContent(GrpcExports.Framed(false, session.Length, session[..10]));
        using var slow = GrpcExports.Call(host.Receiver.GrpcPort, PaymentsToken, held);
        var slowCall = client.SendAsync(slow, TestContext.Current.CancellationToken);
        await held.Written.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
        await AwaitExportingAsync(1);
        using var quick = GrpcExports.Call(host.Receiver.GrpcPort, PaymentsToken, new ByteArrayContent(GrpcExports.Framed(session)));
        using var quickAnswer = await client.SendAsync(quick, TestContext.Current.CancellationToken);
        await quickAnswer.Content.LoadIntoBufferAsync(TestContext.Current.CancellationToken);
        var deadlines = host.Clock.Scheduled();

        host.Move(JustAfter);
        Assert.Equal(expired, host.Receiver.ExpiredConnections());
        held.Release(session[10..]);
        using var slowAnswer = await slowCall;
        await slowAnswer.Content.LoadIntoBufferAsync(TestContext.Current.CancellationToken);
        Assert.Equal(["0", "0"], new[] { quickAnswer, slowAnswer }.Select(answer => answer.TrailingHeaders.GetValues("grpc-status").Single()));
        await AwaitScheduledAsync(deadlines + 1);

        host.Move(JustAfter);
        Assert.Equal(expired + 1, host.Receiver.ExpiredConnections());
    }

    // M2, E2.1: max-connections
    [Fact]
    public async Task Connections_past_the_bound_of_the_receiver_are_closed_as_soon_as_accepted()
    {
        await AwaitConnectionsAsync(0);
        using var first = Idle(Port);
        using var second = Idle(Port);
        await AwaitConnectionsAsync(2);

        using var beyond = Idle(Port);

        Assert.True(ClosedWithin(beyond, 10_000));
        Assert.Equal(2, host.Receiver.Connections());
    }

    // §11 Données: payments-team keeps its traffic 7 days
    [Fact]
    public async Task The_pass_every_ten_minutes_forgets_the_traffic_the_retention_of_its_team_space_no_longer_keeps()
    {
        Assert.Equal(200, (int)(await ExportAsync(host, PaymentsToken, Session())).StatusCode);
        var received = ReceivedTraffic.Exchanges(host);

        host.Move(TimeSpan.FromDays(7) - TimeSpan.FromMinutes(10));
        Assert.Equal(received, ReceivedTraffic.Exchanges(host));
        host.Move(TimeSpan.FromMinutes(20));
        await AwaitExchangesAsync(0);
    }

    // The pass runs asynchronously once the clock fires its timer.
    private async Task AwaitExchangesAsync(int expected)
    {
        var deadline = DateTimeOffset.UtcNow.AddSeconds(10);
        while (ReceivedTraffic.Exchanges(host) != expected && DateTimeOffset.UtcNow < deadline)
        {
            await Task.Delay(20, TestContext.Current.CancellationToken);
        }

        Assert.Equal(expected, ReceivedTraffic.Exchanges(host));
    }

    private async Task AwaitScheduledAsync(int expected)
    {
        var deadline = DateTimeOffset.UtcNow.AddSeconds(10);
        while (host.Clock.Scheduled() < expected && DateTimeOffset.UtcNow < deadline)
        {
            await Task.Delay(20, TestContext.Current.CancellationToken);
        }

        Assert.Equal(expected, host.Clock.Scheduled());
    }

    private async Task AwaitConnectionsAsync(int expected)
    {
        var deadline = DateTimeOffset.UtcNow.AddSeconds(10);
        while (host.Receiver.Connections() != expected && DateTimeOffset.UtcNow < deadline)
        {
            await Task.Delay(20, TestContext.Current.CancellationToken);
        }

        Assert.Equal(expected, host.Receiver.Connections());
    }

    private async Task AwaitExportingAsync(int expected)
    {
        var deadline = DateTimeOffset.UtcNow.AddSeconds(10);
        while (host.Receiver.Exporting() != expected && DateTimeOffset.UtcNow < deadline)
        {
            await Task.Delay(20, TestContext.Current.CancellationToken);
        }

        Assert.Equal(expected, host.Receiver.Exporting());
    }
}
