using System.Net.Http.Json;
using System.Text.Json;
using static Foundry.IntegrationTest.Traffic.OtlpExports;

namespace Foundry.IntegrationTest.Traffic;

/// <summary>
/// Walking skeleton of « Karim reçoit le trafic de sa préproduction et voit les échanges reçus » (E2.1, E2.7; FR-201): the
/// recorded pastry session, exported in protobuf with the token of payments-team to Foundry's OTLP receiver on its own
/// port, through the production wiring, then read back by the HTTP routes of the team space (Java:
/// <c>TrafficReceptionWalkingSkeletonIT</c>).
/// </summary>
[Collection(OtlpReceiverTests.Name)]
public sealed class TrafficReceptionWalkingSkeletonTest(OtlpHost host)
{
    // Walking skeleton of AC-01 — Réception des traces
    [Fact]
    public async Task AC01_karim_exports_his_preproduction_traffic_and_foundry_keeps_its_exchanges()
    {
        var before = (await TrafficRoutes.Listener(host)).GetProperty("exchanges").GetInt32();

        Assert.Equal(200, (int)(await ExportAsync(host, PaymentsToken, Session())).StatusCode);

        var listener = await TrafficRoutes.Listener(host);
        Assert.True(listener.GetProperty("receiving").GetBoolean());
        Assert.Equal(before + 12, listener.GetProperty("exchanges").GetInt32());
        var baba = (await TrafficRoutes.Exchanges(host)).EnumerateArray().First(exchange => exchange.GetProperty("path").GetString() == "/pastry/Baba");
        Assert.Equal(
            ("GET", 200, """{"content-type":"application/json"}""",
                """{"name":"Baba","description":"Delicieux Baba","size":"L","price":3.6,"status":"available"}"""),
            (baba.GetProperty("method").GetString(), baba.GetProperty("status").GetInt32(), baba.GetProperty("responseHeaders").GetRawText(),
                baba.GetProperty("responseBody").GetString()));
    }
}

/// <summary>The traffic routes of the caller's team space, as Karim of payments-team reads them.</summary>
internal static class TrafficRoutes
{
    public static Task<JsonElement> Listener(OtlpHost host) => Get(host, "/api/traffic");

    public static Task<JsonElement> Exchanges(OtlpHost host) => Get(host, "/api/traffic/exchanges");

    private static async Task<JsonElement> Get(OtlpHost host, string route)
    {
        using var client = host.CreateClient();
        using var response = await client.GetAsync(route, TestContext.Current.CancellationToken);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
    }
}
