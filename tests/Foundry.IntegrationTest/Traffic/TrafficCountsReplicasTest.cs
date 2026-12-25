using System.Text.Json;
using System.Text.Json.Nodes;
using Foundry.IntegrationTest.Containers;

namespace Foundry.IntegrationTest.Traffic;

/// <summary>
/// The traffic counts on real hosts (EP-001-S09, FR-102, FR-103, NFR-02), against the shared Microcks of the run, which
/// holds acme-payments 2.3.0 and the label that binds the flow refunds-svc to it: replicas of Foundry on one shared volume
/// receive the calls of refunds.create in OTLP, count them at their pass of ten minutes or at their clean stop, and
/// the projector sums them. The team space shows the same counts whichever replica it asks, after a restart of every
/// replica too; neither it nor the catalogue, nor the files kept, ever hold a value of the traffic; an operation without
/// any call is « no traffic observed ». Every value is one of the story.
/// </summary>
[Collection(SharedInfrastructure.MicrocksCollection)]
public sealed class TrafficCountsReplicasTest(SharedInfrastructure infrastructure) : IClassFixture<StartedContainers>, IDisposable
{
    private const string Refunds = "POST /refunds";
    private const string Capture = "POST /payments/{paymentId}/capture";
    private const string Payment = "pay_31Fz9c";
    private const string Iban = "FR76 3000 6000 0112 3456 7890 189";
    private const string Counts = "/api/traffic/counts";

    private static readonly DateTimeOffset LastCall = new(2026, 12, 9, 10, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Stopped = new(2026, 12, 9, 10, 5, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Opened = new(2026, 12, 9, 10, 30, 0, TimeSpan.Zero);

    /// <summary>A refund of the example: its paymentId, its reason and its amount, 2500 cents.</summary>
    private static readonly string Refund = "{\"paymentId\":\"" + Payment + "\",\"reason\":\"requested_by_customer\",\"amount\":2500}";

    /// <summary>The request body of the call of AC-03: its paymentId, its amount and its IBAN.</summary>
    private static readonly string RequestCarryingValues = "{\"paymentId\":\"" + Payment + "\",\"amount\":2500,\"iban\":\"" + Iban + "\"}";

    /// <summary>The response body of the call of AC-03, which repeats its paymentId and its amount.</summary>
    private static readonly string ResponseRepeatingValues = "{\"paymentId\":\"" + Payment + "\",\"amount\":2500}";

    /// <summary>Every route of the team space that shows something of the traffic, the catalogue's included.</summary>
    private static readonly string[] RoutesShowingTraffic =
        [Counts, "/api/traffic/divergences", "/api/traffic/coverage", "/api/traffic/exchanges", "/api/portal/catalogue",
            "/api/portal/catalogue?scope=mine", "/api/portal/catalogue?scope=common"];

    private readonly DirectoryInfo volume = Directory.CreateTempSubdirectory("foundry-traffic-counts-");

    public void Dispose() => volume.Delete(recursive: true);

    [Fact]
    public async Task Comptes_AdditionnesSurDeuxRepliques()
    {
        var token = TestContext.Current.CancellationToken;
        var microcks = Microcks();
        using var first = new CountsReplica(microcks, volume.FullName, new ManualClock(LastCall));
        using var second = new CountsReplica(microcks, volume.FullName, new ManualClock(LastCall));

        await first.ReceiveAsync(800, Refund, string.Empty, token);
        await second.ReceiveAsync(440, Refund, string.Empty, token);
        first.Clock.MoveTo(LastCall.AddMinutes(10));

        var fromSecond = await second.OperationOnceCountedAsync(Refunds, 1240, token);
        var fromFirst = await first.OperationOnceCountedAsync(Refunds, 1240, token);

        Assert.Equal(1240, CountsReplica.CallsOf(fromFirst));
        Assert.Equal(1240, CountsReplica.CallsOf(fromSecond));
        Assert.Equal(1240, Presence(fromFirst, "reason"));
    }

    [Fact]
    public async Task Comptes_IntactsApresLeRedemarrageDesDeuxRepliques()
    {
        var token = TestContext.Current.CancellationToken;
        var microcks = Microcks();
        using (var first = new CountsReplica(microcks, volume.FullName, new ManualClock(LastCall)))
        using (var second = new CountsReplica(microcks, volume.FullName, new ManualClock(LastCall)))
        {
            await first.ReceiveAsync(800, Refund, string.Empty, token);
            await second.ReceiveAsync(440, Refund, string.Empty, token);
            first.Clock.MoveTo(Stopped);
            second.Clock.MoveTo(Stopped);
        }

        using var restartedFirst = new CountsReplica(microcks, volume.FullName, new ManualClock(Opened));
        using var restartedSecond = new CountsReplica(microcks, volume.FullName, new ManualClock(Opened));

        var fromFirst = await restartedFirst.OperationOnceCountedAsync(Refunds, 1240, token);
        var fromSecond = await restartedSecond.OperationOnceCountedAsync(Refunds, 1240, token);

        Assert.Equal(1240, CountsReplica.CallsOf(fromFirst));
        Assert.Equal(1240, CountsReplica.CallsOf(fromSecond));
    }

    [Fact]
    public async Task AucuneValeurDuTrafic_DansLEspaceDEquipeNiLeCatalogue_ApresUnRedemarrage()
    {
        var token = TestContext.Current.CancellationToken;
        using var restarted = await RestartedAfterTheCallCarryingValues(token);

        Assert.Equal(1, CountsReplica.CallsOf(await restarted.OperationOnceCountedAsync(Refunds, 1, token)));
        foreach (var route in RoutesShowingTraffic)
        {
            var text = await restarted.TextAsync(route, token);
            Assert.All(Values(), value => Assert.DoesNotContain(value, text, StringComparison.Ordinal));
            Assert.DoesNotContain(Leaves(JsonDocument.Parse(text).RootElement), leaf => leaf == "2500");
        }
    }

    [Fact]
    public async Task ComptesPersistes_NeContiennentAucuneValeurDeTrafic()
    {
        var token = TestContext.Current.CancellationToken;
        using var restarted = await RestartedAfterTheCallCarryingValues(token);
        Assert.Equal(1, CountsReplica.CallsOf(await restarted.OperationOnceCountedAsync(Refunds, 1, token)));

        // Read between two passes of the projection, whose files it writes beside then moves in place; its lock holds nothing.
        using var betweenPasses = await ProjectionLockAsync(token);
        var kept = volume.EnumerateFiles("*", SearchOption.AllDirectories).Where(file => file.FullName != betweenPasses.Name).ToList();

        Assert.Contains(kept, file => file.Directory?.Name == "traffic-counts");
        Assert.All(kept, file =>
        {
            var text = File.ReadAllText(file.FullName);
            Assert.All(Values().Where(value => value != Payment), value => Assert.DoesNotContain(value, text, StringComparison.Ordinal));
            Assert.DoesNotContain(Payment, WithoutTheContract(file, text), StringComparison.Ordinal);
            Assert.DoesNotContain(file.Extension == ".json" ? Leaves(JsonDocument.Parse(text).RootElement) : [], leaf => leaf == "2500");
        });
    }

    [Fact]
    public async Task UneOperationSansAppel_ResteSansTraficObserve_ApresUnRedemarrage()
    {
        var token = TestContext.Current.CancellationToken;
        using var restarted = await RestartedAfterTheCallCarryingValues(token);
        Assert.Equal(1, CountsReplica.CallsOf(await restarted.OperationOnceCountedAsync(Refunds, 1, token)));

        var capture = CountsReplica.Operation(await restarted.ReadAsync(Counts, token), Capture);

        Assert.NotNull(capture);
        var shown = capture.Value;
        Assert.Equal("no-traffic-observed", shown.GetProperty("traffic").GetString());
        Assert.Equal("not-reported", shown.GetProperty("impact").GetString());
        Assert.Equal(JsonValueKind.Null, shown.GetProperty("calls").ValueKind);
        Assert.Equal(JsonValueKind.Null, shown.GetProperty("breaking").ValueKind);
        Assert.Empty(shown.GetProperty("divergences").EnumerateArray());
    }

    /// <summary>
    /// A replica receives the call of AC-03 at 10:00, stops cleanly at 10:05, and a replica starts on the same volume
    /// at 10:30: the replica restarted, which sums the counts at its start.
    /// </summary>
    private async Task<CountsReplica> RestartedAfterTheCallCarryingValues(CancellationToken token)
    {
        var microcks = Microcks();
        using (var stopped = new CountsReplica(microcks, volume.FullName, new ManualClock(LastCall)))
        {
            await stopped.ReceiveAsync(1, RequestCarryingValues, ResponseRepeatingValues, token);
            stopped.Clock.MoveTo(Stopped);
        }

        return new CountsReplica(microcks, volume.FullName, new ManualClock(Opened));
    }

    /// <summary>The URL of the shared Microcks, acme-payments 2.3.0 and its label imported.</summary>
    private string Microcks()
    {
        infrastructure.Microcks.ImportAsMainArtifact(SharedInfrastructure.Simulation("reference/traffic-counts/acme-payments-2.3.0.yaml"));
        infrastructure.Microcks.ImportAsSecondaryArtifact(SharedInfrastructure.Simulation("reference/traffic-counts/acme-payments-2.3.0-metadata.yaml"));
        return infrastructure.Microcks.GetHttpEndpoint().ToString().TrimEnd('/');
    }

    /// <summary>The values the calls carried, and their bodies: none may be shown nor kept.</summary>
    /// <summary>The lock of the catalogue projection, taken once the pass in progress, if any, has ended.</summary>
    private async Task<FileStream> ProjectionLockAsync(CancellationToken token)
    {
        var file = Path.Combine(volume.FullName, ".catalogue", "projection.lock");
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        var deadline = DateTimeOffset.UtcNow + TimeSpan.FromSeconds(30);
        while (true)
        {
            try
            {
                return new FileStream(file, FileMode.OpenOrCreate, FileAccess.Write, FileShare.None);
            }
            catch (IOException) when (DateTimeOffset.UtcNow < deadline)
            {
                await Task.Delay(TimeSpan.FromMilliseconds(100), token);
            }
        }
    }

    private static string[] Values() => [Payment, Iban, Iban.Replace(" ", string.Empty, StringComparison.Ordinal), "requested_by_customer", RequestCarryingValues, ResponseRepeatingValues];

    /// <summary>
    /// What this file keeps but the text of a contract, as its team published it in Microcks: a contract of the shared Microcks
    /// names the payment of the examples in its own dispatching rules, which no traffic wrote there.
    /// </summary>
    private static string WithoutTheContract(FileInfo file, string text)
    {
        if (file.Directory?.Name != "operations")
        {
            return text;
        }

        var kept = JsonNode.Parse(text)!.AsObject();
        kept.Remove("text");
        return kept.ToJsonString();
    }

    private static int? Presence(JsonElement? operation, string field) =>
        operation?.GetProperty("fields").EnumerateArray()
            .Where(shown => shown.GetProperty("field").GetString() == field)
            .Select(shown => (int?)shown.GetProperty("calls").GetInt32())
            .FirstOrDefault();

    /// <summary>Every text and number a JSON document holds.</summary>
    private static IEnumerable<string> Leaves(JsonElement element) => element.ValueKind switch
    {
        JsonValueKind.Object => element.EnumerateObject().SelectMany(property => Leaves(property.Value)),
        JsonValueKind.Array => element.EnumerateArray().SelectMany(Leaves),
        JsonValueKind.String => [element.GetString() ?? string.Empty],
        JsonValueKind.Number => [element.GetRawText()],
        _ => [],
    };
}
