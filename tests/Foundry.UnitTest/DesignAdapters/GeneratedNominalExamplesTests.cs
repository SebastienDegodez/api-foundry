using System.Text.Json.Nodes;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Draws;
using Foundry.Infrastructure.OpenApi;

namespace Foundry.UnitTest.DesignAdapters;

/// <summary>What the generation makes of a contract read by the real reader: the nominal example carries every required property, at every level of a model.</summary>
public sealed class GeneratedNominalExamplesTests
{
    private const string Contract = """
        openapi: 3.0.3
        info: {title: Shop API, version: "1"}
        paths:
          /orders:
            get:
              responses:
                "200":
                  description: orders
                  content:
                    application/json:
                      schema: {$ref: '#/components/schemas/Order'}
        components:
          schemas:
            Order:
              type: object
              required: [name, lines]
              properties:
                name: {type: string, format: uuid}
                lines: {type: array, items: {$ref: '#/components/schemas/Line'}}
            Line:
              type: object
              required: [name, product]
              properties:
                name: {type: string, format: uuid}
                product: {$ref: '#/components/schemas/Product'}
            Product:
              type: object
              required: [name, category]
              properties:
                name: {type: string, format: uuid}
                category: {$ref: '#/components/schemas/Category'}
            Category:
              type: object
              required: [name, country]
              properties:
                name: {type: string, format: uuid}
                country: {$ref: '#/components/schemas/Country'}
            Country:
              type: object
              required: [name]
              properties:
                name: {type: string, format: uuid}
        """;

    [Fact]
    public async Task TheNominalExampleHasTheRequiredNameAtEveryLevelOfAnAcyclicModel()
    {
        var contract = await new OpenApiContractReader().ReadAsync(Contracts.Inline(Contract), TestContext.Current.CancellationToken);
        var resolution = ValueResolution.Of(new Seed("4211"), ExamplesMode.RequiredOnly, ValueLanguage.French, new DigestDrawSource());

        var example = ExampleDesigner.Standard().Design(contract, resolution).Examples.Stream().Single();

        var body = JsonNode.Parse(example.Response().Payload!.Body!.Json)!;
        var line = body["lines"]![0]!;
        var country = line["product"]!["category"]!["country"]!;
        Assert.False(string.IsNullOrEmpty((string?)body["name"]));
        Assert.False(string.IsNullOrEmpty((string?)line["name"]));
        Assert.False(string.IsNullOrEmpty((string?)line["product"]!["name"]));
        Assert.False(string.IsNullOrEmpty((string?)line["product"]!["category"]!["name"]));
        Assert.False(string.IsNullOrEmpty((string?)country["name"]));
    }
}
