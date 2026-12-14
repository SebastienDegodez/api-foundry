using System.Globalization;
using System.Text;
using static Foundry.IntegrationTest.Traffic.OtlpBoundsHost;
using static Foundry.IntegrationTest.Traffic.OtlpExports;

namespace Foundry.IntegrationTest.Traffic;

/// <summary>
/// The bounds of the OTLP receiver as an operator sets them (E2.1, §11 Innocuité; <see cref="OtlpBoundsHost"/>): the size
/// of a request, how far a gzip request inflates, how many exports are read at once and the bytes they reserve, in all and
/// for one team space, over HTTP and gRPC alike. The exports that hold a slot stall until the test closes them.
/// </summary>
public sealed class ReceptionBoundsApiTest(OtlpBoundsHost host) : IClassFixture<OtlpBoundsHost>
{
    private int Port => host.Receiver.Port;

    private int GrpcPort => host.Receiver.GrpcPort;

    // Untrusted input: max-request-size, declared before the body, or in the prefix of a gRPC message
    [Fact]
    public async Task An_export_over_the_request_size_is_refused_before_its_body_and_one_of_exactly_that_size_is_read()
    {
        var exactlyTheSize = new byte[OneMiB];

        Assert.Equal("HTTP/1.1 413 Request Entity Too Large", DeclaredLengthAnswer(Port, PaymentsToken, OneMiB + 1));
        Assert.Equal(400, (int)(await ExportAsync(host, PaymentsToken, exactlyTheSize)).StatusCode);
        Assert.Equal(GrpcExports.ResourceExhausted, (await GrpcExports.ExportAsync(GrpcPort, PaymentsToken, GrpcExports.Framed(false, OneMiB + 1, []))).GrpcStatus);
        Assert.Equal(GrpcExports.InvalidArgument, (await GrpcExports.ExportAsync(GrpcPort, PaymentsToken, GrpcExports.Framed(exactlyTheSize))).GrpcStatus);
    }

    // Untrusted input: max-inflation-ratio and max-decompressed-size; a gzip request may always inflate to 1 MiB
    [Fact]
    public async Task A_gzip_export_inflates_to_four_times_its_size_and_never_past_three_mebibytes()
    {
        var withinFourTimes = Inflating(randomBytes: 400_000, inflated: 1_450_000);
        var pastFourTimes = Inflating(randomBytes: 300_000, inflated: 1_400_000);
        var pastThreeMebibytes = Inflating(randomBytes: 900_000, inflated: 3_400_000);
        Assert.True(withinFourTimes.Inflated > OneMiB && withinFourTimes.Inflated <= 4 * withinFourTimes.Gzip.Length, withinFourTimes.ToString());
        Assert.True(pastFourTimes.Inflated > 4 * pastFourTimes.Gzip.Length && pastFourTimes.Inflated <= MostInflated, pastFourTimes.ToString());
        Assert.True(pastThreeMebibytes.Inflated > MostInflated && pastThreeMebibytes.Inflated <= 4 * pastThreeMebibytes.Gzip.Length, pastThreeMebibytes.ToString());

        List<int> answered = [];
        foreach (var export in new[] { withinFourTimes, pastFourTimes, pastThreeMebibytes })
        {
            answered.Add((int)(await PostAsync(host, "/v1/traces", export.Gzip, "Content-Type", Protobuf, "Content-Encoding", "gzip", "x-foundry-token", PaymentsToken)).StatusCode);
        }

        Assert.Equal([200, 413, 413], answered);
    }

    // concurrent-exports: 2 in all, one for a team space while it reads one; freed once closed
    [Fact]
    public async Task Two_exports_are_read_at_once_and_a_team_space_that_reads_one_waits_for_it()
    {
        var session = Session();
        using (var payments = Stall(Port, PaymentsToken, 1_000))
        {
            await AwaitExportingAsync(1);
            var secondOfPayments = await ExportAsync(host, PaymentsToken, session);
            using var claims = Stall(Port, ClaimsToken, 1_000);
            await AwaitExportingAsync(2);
            var third = await ExportAsync(host, PausedToken, session);

            Assert.Equal((429, "1", true), ((int)secondOfPayments.StatusCode, RetryAfter(secondOfPayments), secondOfPayments.Headers.ConnectionClose));
            Assert.Equal(429, (int)third.StatusCode);
        }

        await AwaitExportingAsync(0);
        Assert.Equal(200, (int)(await ExportAsync(host, PaymentsToken, session)).StatusCode);
    }

    // in-flight-budget: a gzip request reserves its size and what it may inflate to, before a byte is read; a team space
    // that reads none may take the whole budget
    [Fact]
    public async Task A_team_space_that_reads_none_may_reserve_the_whole_budget_and_no_other_export_gets_in_until_it_is_freed()
    {
        var session = Session();
        using (var gzip = Stall(Port, PaymentsToken, OneMiB, "gzip"))
        {
            // 1 MiB and the 3 MiB it may inflate to: the 4 MiB of the budget
            await AwaitExportingAsync(1);
            Assert.Equal(429, (int)(await ExportAsync(host, ClaimsToken, session)).StatusCode);
        }

        await AwaitExportingAsync(0);
        Assert.Equal(200, (int)(await ExportAsync(host, ClaimsToken, session)).StatusCode);
    }

    // in-flight-budget over gRPC: a compressed message reserves what it may inflate to, a plain one only its length
    [Fact]
    public async Task A_grpc_message_reserves_what_it_may_inflate_to_only_when_compressed()
    {
        var session = Session();

        Assert.Equal(429, await WhileGrpcHoldsAsync(GrpcExports.Framed(true, OneMiB, new byte[10]), "grpc-encoding", "gzip"));
        Assert.Equal(200, await WhileGrpcHoldsAsync(GrpcExports.Framed(false, OneMiB, new byte[10])));
        Assert.Equal(200, (int)(await ExportAsync(host, ClaimsToken, session)).StatusCode);
    }

    /// <summary>The status a small export of claims-team gets while payments-team's gRPC call holds this much of its message.</summary>
    private async Task<int> WhileGrpcHoldsAsync(byte[] held, params string[] headers)
    {
        using var client = GrpcExports.Client();
        using var cancelled = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        using var call = GrpcExports.Call(GrpcPort, PaymentsToken, new HeldContent(held), headers);
        var calling = client.SendAsync(call, cancelled.Token);
        await AwaitExportingAsync(1);
        var status = (int)(await ExportAsync(host, ClaimsToken, Session())).StatusCode;
        await cancelled.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => calling);
        await AwaitExportingAsync(0);
        return status;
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

    /// <summary>A gzip export and how many bytes it inflates to.</summary>
    private sealed record GzipExport(byte[] Gzip, int Inflated)
    {
        public override string ToString() => string.Create(CultureInfo.InvariantCulture, $"{Gzip.Length} bytes of gzip inflating to {Inflated}");
    }

    /// <summary>
    /// An export of one call whose response body holds that many random bytes in hexadecimal (about one byte of gzip each)
    /// and as many <c>a</c> as it takes to inflate to about that size (next to nothing in gzip): its ratio set by the two.
    /// </summary>
    private static GzipExport Inflating(int randomBytes, int inflated)
    {
        var random = new Random(randomBytes);
        var noise = new byte[randomBytes];
        random.NextBytes(noise);
        var body = new StringBuilder(Convert.ToHexString(noise)).Append('a', inflated - (2 * randomBytes)).ToString();
        var export = Export([new ServerCall("GET", "/pastry/Inflated", 200, body)], 0);
        return new GzipExport(Gzip(export), export.Length);
    }
}
