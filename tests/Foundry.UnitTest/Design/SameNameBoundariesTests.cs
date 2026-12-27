using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.OpenApi;

namespace Foundry.UnitTest.Design;

/// <summary>
/// The examples of the boundary values and of the partitions, when fields of one request have the same written name: each
/// field keeps examples of its own, and none stops the generation.
/// </summary>
public sealed class SameNameBoundariesTests
{
    private const string Bounded = "{type: integer, minimum: 1}";
    private const string Nested = "{type: object, properties: {b: {type: integer, minimum: 1}}}";

    [Theory]
    [InlineData("/payments", "amount in query", "amount: " + Bounded, "query-amount, amount")]
    [InlineData("/payments/{amount}", "amount in path", "amount: " + Bounded, "path-amount, amount")]
    [InlineData("/payments", "amount in query, query-amount in query", "amount: " + Bounded, "query-amount, query-query-amount, amount")]
    [InlineData("/payments", "query-amount in query, amount in query", "amount: " + Bounded, "query-amount, query-query-amount, amount")]
    [InlineData("/payments", "a.b in query", "a: " + Nested, "query-a.b, a.b")]
    [InlineData("/payments", "limit in query", "a: " + Nested + ", a.b: " + Bounded, "limit, a.b, body-a.b")]
    [InlineData("/payments/{id}", "id in path, limit in query", "amount: " + Bounded, "id, limit, amount")]
    public async Task EachFieldKeepsItsBoundariesUnderANameOfItsOwn(string path, string parameters, string properties, string names)
    {
        var examples = await DesignAsync(new ConstraintExampleDesigner(ExampleLabel.Of(Technique.BoundaryValues), new BoundaryValuesV1()), path, parameters, properties);

        Assert.Equal(
            names.Split(", ").SelectMany(name => new[] { $"boundary.values {name} 1", $"boundary.values {name} 0" }),
            examples.Select(example => example.Name()));
    }

    [Fact]
    public async Task FieldsOfTheSameNameWithoutACommonValueKeepTheirName()
    {
        var examples = await DesignAsync(
            new ConstraintExampleDesigner(ExampleLabel.Of(Technique.BoundaryValues), new BoundaryValuesV1()),
            "/payments",
            "amount in query, limit in query",
            "amount: {type: integer, minimum: 10}, limit: {type: integer}");

        Assert.Equal(
            [
                "boundary.values amount 1",
                "boundary.values amount 0",
                "boundary.values limit 1",
                "boundary.values limit 0",
                "boundary.values amount 10",
                "boundary.values amount 9",
            ],
            examples.Select(example => example.Name()));
    }

    [Fact]
    public async Task AValueWithoutAResponseTakesNoName()
    {
        var examples = await DesignAsync(
            new ConstraintExampleDesigner(ExampleLabel.Of(Technique.BoundaryValues), new BoundaryValuesV1()),
            "/payments",
            "amount in query",
            "amount: {type: integer, minimum: 0}",
            errors: "");

        Assert.Equal(["boundary.values amount 1", "boundary.values amount 0"], examples.Select(example => example.Name()));
    }

    [Fact]
    public async Task TheNameTellsTheFieldThatVaries()
    {
        var examples = await DesignAsync(
            new ConstraintExampleDesigner(ExampleLabel.Of(Technique.EquivalencePartitions), new EquivalencePartitionsV1()),
            "/payments",
            "currency in query",
            "currency: {type: string, enum: [EUR, USD]}",
            "{type: string, enum: [EUR, USD]}");

        Assert.All(
            examples,
            example => Assert.Equal(
                example.Name().StartsWith("equivalence.partitions query-currency ", StringComparison.Ordinal) ? "request.parameters.currency" : "request.body.currency",
                Assert.Single(example.Values().Values, value => value.Origin().Equals(ValueOrigin.SetBy(ExampleLabel.Of(Technique.EquivalencePartitions)))).Path.Text));
        Assert.Equal(4, examples.Count);
    }

    private static async Task<List<Example>> DesignAsync(
        ConstraintExampleDesigner technique, string path, string parameters, string properties, string schema = Bounded,
        string errors = "\"400\": {description: invalid}")
    {
        var declared = parameters.Split(", ").Select(parameter => parameter.Split(" in "))
            .Select(parameter => "{name: " + parameter[0] + ", in: " + parameter[1] + ", required: true, schema: " + schema + "}");
        var text = """
            openapi: 3.0.3
            info: {title: Payments, version: "1.0"}
            paths:
              PATH:
                post:
                  parameters: [PARAMETERS]
                  requestBody:
                    content:
                      application/json:
                        schema: {type: object, properties: {PROPERTIES}}
                  responses:
                    "201": {description: created}
                    ERRORS
            """.Replace("PATH", path, StringComparison.Ordinal)
            .Replace("PARAMETERS", string.Join(", ", declared), StringComparison.Ordinal)
            .Replace("ERRORS", errors, StringComparison.Ordinal)
            .Replace("PROPERTIES", properties, StringComparison.Ordinal);
        var contract = await new OpenApiContractReader().ReadAsync(new ContractDocument("payments.yaml", text), TestContext.Current.CancellationToken);
        var resolution = ValueResolution.Of(new Seed("4211"), ExamplesMode.Complete, ValueLanguage.French, new SeededDrawSource());
        return [.. new ExampleDesigner([technique]).Design(contract, resolution).Examples.Stream()];
    }
}
