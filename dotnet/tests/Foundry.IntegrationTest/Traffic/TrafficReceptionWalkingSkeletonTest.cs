using static Foundry.IntegrationTest.Traffic.OtlpExports;

namespace Foundry.IntegrationTest.Traffic;

/// <summary>
/// Walking skeleton of « Karim reçoit le trafic de sa préproduction et voit les échanges reçus » (E2.1, E2.7; FR-201): the
/// recorded pastry session, exported in protobuf with the token of payments-team to Foundry's OTLP receiver on its own
/// port, through the production wiring, then read back from what the team space keeps (Java:
/// <c>TrafficReceptionWalkingSkeletonIT</c>, which reads it through <c>/api/traffic</c>, a route of M5).
/// </summary>
[Collection(OtlpReceiverTests.Name)]
public sealed class TrafficReceptionWalkingSkeletonTest(OtlpHost host)
{
    // Walking skeleton of AC-01 — Réception des traces
    [Fact]
    public async Task AC01_karim_exports_his_preproduction_traffic_and_foundry_keeps_its_exchanges()
    {
        var before = ReceivedTraffic.Exchanges(host);

        Assert.Equal(200, (int)(await ExportAsync(host, PaymentsToken, Session())).StatusCode);

        Assert.Equal(before + 12, ReceivedTraffic.Exchanges(host));
        var baba = ReceivedTraffic.OfPath(host, "/pastry/Baba")[0];
        Assert.Equal(
            ("GET", 200, "content-type=application/json",
                """{"name":"Baba","description":"Delicieux Baba","size":"L","price":3.6,"status":"available"}"""),
            (baba.Method, baba.Status, baba.ResponseHeaders, baba.ResponseBody));
    }
}
