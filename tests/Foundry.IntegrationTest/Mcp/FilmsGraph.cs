using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.IntegrationTest.Mcp;

/// <summary>The GraphQL API films-graph of payments-team as a pass keeps it: one query, what its schema says of it, and two examples, one of them reviewed in Foundry.</summary>
internal static class FilmsGraph
{
    public const string Film = "QUERY film";
    private static readonly ApiIdentity Api = ApiIdentity.Of("films-graph", "1.0.0");

    /// <summary>Its entry in the catalogue, with the example a person reviewed.</summary>
    public static CatalogueEntry Of(ApiImport import, DeliveredApiExample reviewed) =>
        new CatalogueEntry(new ServedApi(Api, ApiProtocol.GraphQl), import).ExaminedAs(ApiExamples.Of([reviewed with { Example = new ExampleOfOperation(new OperationKey(Film), "relu") }]));

    public static Task KeepAsync(IApiOperationsStoreGateway store) => store.WriteAsync(
        Api,
        new CatalogueOperationDescription([new CatalogueOperation(Film, null, null, [])])
        {
            GraphQl = new CatalogueGraphQl(
                true,
                [new CatalogueGraphQlRoot("QUERY", "Query")],
                [
                    new CatalogueGraphQlType("Query", "object") { Fields = [new CatalogueGraphQlField("film", "Film") { Description = "Un long métrage", Arguments = [new CatalogueGraphQlField("id", "String!")] }] },
                    new CatalogueGraphQlType("Film", "object") { Fields = [new CatalogueGraphQlField("starCount", "Int") { Deprecation = "Utilisez rating" }, new CatalogueGraphQlField("title", "String!")] },
                ])
            {
                Mocks = [new CatalogueGraphQlMock(Film, "arguments", [Example("relu", "VU-1"), Example("importe", "CACHE-2")])],
            },
        },
        new OperationsTraffic(ApiFoundryMcp.TrafficCountedAt, []),
        [],
        CancellationToken.None);

    private static CatalogueGraphQlExample Example(string name, string value) =>
        new(name, "query film($id: String!) { film(id: $id) { title } }", $$$$"""{"data":{"film":{"title":"{{{{value}}}}"}}}""", "itself") { Variables = $$"""{"id":"{{value}}"}""" };
}
