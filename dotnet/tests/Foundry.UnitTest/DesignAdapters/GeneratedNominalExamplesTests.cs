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
    public void TheNominalExampleHasTheRequiredNameAtEveryLevelOfAnAcyclicModel()
    {
        var contract = new OpenApiContractReader().Read(Contracts.Inline(Contract));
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

    private const string PetContract = """
        openapi: 3.0.3
        info: {title: Pet API, version: "1"}
        paths:
          /pets:
            post:
              requestBody:
                required: true
                content:
                  application/json:
                    schema: {$ref: '#/components/schemas/Pet'}
              responses:
                "201":
                  description: created
                  content:
                    application/json:
                      schema: {$ref: '#/components/schemas/Pet'}
        components:
          schemas:
            Pet:
              type: object
              required: [name, tag]
              properties:
                name: {type: string}
                tag: {type: string, minLength: 2, maxLength: 4}
                nickname: {type: string}
        """;

    [Theory]
    [InlineData(true, "name,tag")]
    [InlineData(false, "name,tag,nickname")]
    public void TheNominalExampleSendsAndAnswersEveryFreeTextOfItsMode(bool requiredOnly, string fields)
    {
        var contract = new OpenApiContractReader().Read(Contracts.Inline(PetContract));
        var resolution = ValueResolution.Of(new Seed("4211"), requiredOnly ? ExamplesMode.RequiredOnly : ExamplesMode.Complete, ValueLanguage.French, new DigestDrawSource());

        var example = ExampleDesigner.Standard().Design(contract, resolution).Examples.Stream().Single();

        foreach (var body in new[] { example.Request().Body!.Json, example.Response().Payload!.Body!.Json })
        {
            var pet = JsonNode.Parse(body)!.AsObject();
            Assert.Equal(fields, string.Join(",", pet.Select(member => member.Key)));
            Assert.All(pet, member => Assert.False(string.IsNullOrEmpty((string?)member.Value)));
            Assert.InRange(((string?)pet["tag"])!.Length, 2, 4);
        }
    }
}
