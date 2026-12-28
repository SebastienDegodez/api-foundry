using System.Text.Json.Nodes;
using Foundry.Infrastructure.Checks;

namespace Foundry.UnitTest.ContractScores;

/// <summary>A schema made of thousands of others, each made of the next, is built and evaluated: it never overflows the stack, which would end the process.</summary>
public sealed class DeepSchemasTest
{
    [Theory]
    [InlineData(100)]
    [InlineData(3_000)]
    public void What_the_last_schema_of_a_chain_refuses_is_told(int links)
    {
        var schemas = new JsonObject(Enumerable.Range(0, links).Select(link => KeyValuePair.Create(
            "a" + link, (JsonNode?)new JsonObject { ["allOf"] = new JsonArray(new JsonObject { ["$ref"] = "#/components/schemas/a" + (link + 1) }) })))
        {
            ["a" + links] = new JsonObject { ["type"] = "integer" },
        };
        var document = new JsonObject { ["components"] = new JsonObject { ["schemas"] = schemas } };

        var schema = ContractSchema.Of(document, new JsonObject { ["$ref"] = "#/components/schemas/a0" }, _ => { });

        Assert.Equal("type", Assert.Single(schema.Violations(JsonValue.Create("three"))).Keyword);
        Assert.Empty(schema.Violations(JsonValue.Create(3)));
    }

    [Fact]
    public void What_a_deep_schema_throws_is_thrown_to_the_caller() =>
        Assert.Throws<InvalidOperationException>(() => DeepStack.For<int>(1_000, () => throw new InvalidOperationException()));
}
