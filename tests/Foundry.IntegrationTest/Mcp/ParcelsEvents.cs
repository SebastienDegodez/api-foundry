using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.IntegrationTest.Mcp;

/// <summary>The Events API parcels-events of payments-team as a pass keeps it: one channel, whose name holds a slash, its message and its example.</summary>
internal static class ParcelsEvents
{
    public const string Sent = "SUBSCRIBE parcels/sent";
    private static readonly ApiIdentity Api = ApiIdentity.Of("parcels-events", "1.0.0");

    /// <summary>Its entry in the catalogue.</summary>
    public static CatalogueEntry Of(ApiImport import) => new(new ServedApi(Api, ApiProtocol.Events), import);

    public static Task KeepAsync(IApiOperationsStoreGateway store)
    {
        var tracking = new CatalogueField("trackingNumber", "payload", new CatalogueFieldType("string", null, null, null), true, new CatalogueFieldRules([], null, null, null, null, null, null, null));
        var channel = new CatalogueChannel(Sent, "sends", "parcels/sent", [], [new CatalogueMessage("ParcelSent", new CatalogueContent(true, new CatalogueFieldType("object", null, null, null), [tracking])) { Title = "Colis expédié" }]);
        var mock = new CatalogueEventMock(Sent, 3, ["KAFKA"], ["parcels/sent"], [new CatalogueEventExample("colis", [], """{"trackingNumber":"T1"}""") { OfContract = true }]);
        return store.WriteAsync(
            Api,
            new CatalogueOperationDescription([new CatalogueOperation(Sent, null, null, [])])
            {
                Channels = new CatalogueChannels(true, [channel], []) { Mocks = new CatalogueEventMocks(true, [3], [new CatalogueEventBroker("KAFKA", "kafka.acme.internal:9092")], [mock]) },
            },
            new OperationsTraffic(ApiFoundryMcp.TrafficCountedAt, []),
            [],
            CancellationToken.None);
    }
}
