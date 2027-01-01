using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.IntegrationTest.Mcp;

/// <summary>The gRPC service StayService of payments-team as a pass keeps it: one method, what its contract says of it, and two examples, one of them reviewed in Foundry.</summary>
internal static class StaysGrpc
{
    public const string Service = "acme.stays.v1.StayService";
    public const string Book = "BookStay";
    private static readonly ApiIdentity Api = ApiIdentity.Of(Service, "v1");

    /// <summary>Its entry in the catalogue, with the example a person reviewed.</summary>
    public static CatalogueEntry Of(ApiImport import, DeliveredApiExample reviewed) =>
        new CatalogueEntry(new ServedApi(Api, ApiProtocol.Grpc), import).ExaminedAs(ApiExamples.Of([reviewed with { Example = new ExampleOfOperation(new OperationKey(Book), "relu") }]));

    public static Task KeepAsync(IApiOperationsStoreGateway store) => store.WriteAsync(
        Api,
        new CatalogueOperationDescription([new CatalogueOperation(Book, null, null, [])])
        {
            Grpc = new CatalogueGrpc(
                true,
                [new CatalogueGrpcMethod(Book, ".acme.stays.v1.StayRequest", ".acme.stays.v1.StayReply") { Description = "Réserve un séjour" }],
                [
                    new CatalogueGrpcMessage(".acme.stays.v1.StayRequest", [new CatalogueGrpcField("guest", 1, "string", "singular"), new CatalogueGrpcField("night_count", 2, "int32", "singular")]),
                    new CatalogueGrpcMessage(".acme.stays.v1.StayReply", [new CatalogueGrpcField("stay_code", 1, "string", "singular")]),
                ],
                [])
            {
                Mocks = [new CatalogueGrpcMock(Book, "fields", [Example("relu", "VU-1"), Example("importe", "CACHE-2")]) { Compared = ["guest"] }],
            },
        },
        new OperationsTraffic(ApiFoundryMcp.TrafficCountedAt, []),
        [],
        CancellationToken.None);

    private static CatalogueGrpcExample Example(string name, string value) => new(name, $$"""{"guest":"{{value}}"}""", $$"""{"stay_code":"{{value}}"}""", "itself");
}
