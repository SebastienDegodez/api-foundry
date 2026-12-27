using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.OpenApi;
using Foundry.UnitTest.Design;

namespace Foundry.UnitTest.RequestHeaders;

/// <summary>
/// The value a request sends in a header (#965), beyond request-headers.feature: how a value that is no text is written, what a
/// contract that gives none leaves, and what a scenario or a stricter contract makes of it.
/// </summary>
public sealed class HeaderValuesTests
{
    private static readonly OperationKey Read = new("GET /orders");

    [Theory]
    [InlineData("schema: {type: string}, example: 'say \"hi\"'", "say \"hi\"")]
    [InlineData("schema: {type: integer}, example: 12", "12")]
    [InlineData("schema: {type: boolean}, example: true", "true")]
    [InlineData("schema: {type: array, items: {type: string}}, example: [a, b]", "a,b")]
    [InlineData("schema: {type: array, items: {type: integer, example: 7}}", "7")]
    [InlineData("examples: {first: {value: one}, second: {value: two}}", "one")]
    public async Task AHeaderIsSentAsText(string declaration, string text)
    {
        var nominal = Example(await DesignAsync(Contract("{name: X-Value, in: header, required: true, " + declaration + "}")), "nominal");

        Assert.Equal(text, nominal.Request().Parameters.Header("X-Value"));
        Assert.Empty(nominal.Values().Notes);
    }

    [Theory]
    [InlineData("schema: {type: array, items: {type: string}}")]
    [InlineData("schema: {type: object, properties: {role: {type: string, example: admin}}}")]
    [InlineData("content: {application/json: {schema: {type: object}}}")]
    [InlineData("schema: {}, example: {role: admin}")]
    [InlineData("schema: {type: array, items: {type: object, properties: {role: {type: string, example: admin}}}}")]
    [InlineData("schema: {type: string}, example: \"a\\nb\"")]
    [InlineData("schema: {type: string, nullable: true}, example: null")]
    public async Task ARequiredHeaderWithoutTextIsNotedAndHasNoNegative(string declaration)
    {
        var examples = await DesignAsync(Contract("{name: X-Value, in: header, required: true, " + declaration + "}"));

        var nominal = Assert.Single(examples);
        Assert.False(nominal.Request().Parameters.SendsHeaders());
        Assert.Empty(nominal.Values().Values);
        Assert.Equal([new ValueNote(new ValuePath("request.headers.X-Value"), "RequiredValueToComplete")], nominal.Values().Notes);
    }

    [Fact]
    public async Task AnOptionalHeaderWithoutValueIsLeftOutInSilence()
    {
        var nominal = Assert.Single(await DesignAsync(Contract("{name: X-Value, in: header, schema: {type: string}}")));

        Assert.False(nominal.Request().Parameters.SendsHeaders());
        Assert.Empty(nominal.Values().Notes);
    }

    [Fact]
    public async Task EachRequiredHeaderIsLeftOutAloneAndTheOthersAreSentWithTheMediaTypeAsked()
    {
        var examples = await DesignAsync(Contract("{name: X-A, in: header, required: true, example: a}, {name: X-B, in: header, required: true, example: b}"));

        Assert.Equal(["nominal", "negative-required-X-A", "negative-required-X-B"], examples.Select(example => example.Name()));
        Assert.Equal(["X-A", "X-B"], examples[0].Request().Parameters.HeaderNames());
        Assert.Equal(["X-B", "Accept"], examples[1].Request().Parameters.HeaderNames());
        Assert.Equal(["X-A", "Accept"], examples[2].Request().Parameters.HeaderNames());
        Assert.Equal([new ValuePath("request.headers.X-A")], examples[2].Values().Values.Where(value => value.Path.Text.StartsWith("request.", StringComparison.Ordinal)).Select(value => value.Path));
    }

    [Theory]
    [InlineData("x_channel", "web", "web", true)]
    [InlineData("x_channel", "fax", "fax", false)]
    [InlineData("other", "fax", "app", true)]
    public async Task AScenarioGivesAHeaderItsValueNotedWhenTheContractRejectsIt(string cell, string value, string sent, bool valid)
    {
        var contract = await ReadAsync(Contract("{name: X-Channel, in: header, schema: {type: string, pattern: '^(web|app)$'}}, {name: X-Tags, in: header, schema: {type: array, items: {type: string}}}"));
        var scenario = Scenario.Of("features/orders.feature", "Lire", [], [], new ScenarioRows([new OrderedDictionary<string, string> { [cell] = value, ["X-Tags"] = "t" }]));
        var link = new ScenarioLink(scenario, Read, LinkOrigin.Tag, new Dictionary<string, string>());

        var example = Assert.Single(ScenarioExampleDesigner.Design(contract, new ScenarioCoverage([link], [], []), Resolution()).Stream());

        Assert.Equal(valid, example.IsValid());
        Assert.Equal(sent, example.Request().Parameters.Header("X-Channel"));
        Assert.Equal(valid ? [] : [new ValueNote(new ValuePath("request.headers.X-Channel"), "OutsideContract")], example.Values().Notes);
    }

    [Theory]
    [InlineData("{name: id, in: query, required: true, schema: {type: string}, example: q}, ", "deprecated: false")]
    [InlineData("", "requestBody: {content: {application/json: {schema: {type: object, required: [id], properties: {id: {type: string, example: b}}}}}}")]
    public async Task EachNegativeHasANameOfItsOwnWhateverTheHeadersAreCalled(string query, string body)
    {
        var examples = await DesignAsync(Contract(query + "{name: id, in: header, required: true, example: h}, {name: header-id, in: header, required: true, example: i}", body));

        Assert.Equal(
            ["negative-required-id", "negative-required-header-id", "negative-required-header-header-id"],
            examples.Select(example => example.Name()).Where(name => name.StartsWith("negative-required", StringComparison.Ordinal)));
        Assert.Null(Example(examples, "negative-required-header-id").Request().Parameters.Header("id"));
        Assert.Null(Example(examples, "negative-required-header-header-id").Request().Parameters.Header("header-id"));
    }

    [Theory]
    [InlineData("schema: {type: array, items: {type: string}}, example: [a, b]", "a,b")]
    [InlineData("schema: {type: array, items: {type: string, enum: [p, q]}}", "p")]
    [InlineData("schema: {type: integer}, example: 12", "12")]
    public async Task AHeaderIsTracedOnceAsTheTextItIsSentAs(string declaration, string text)
    {
        var nominal = Example(await DesignAsync(Contract("{name: X-Value, in: header, required: true, " + declaration + "}")), "nominal");

        Assert.Equal([new ValueTrace(new ValuePath("request.headers.X-Value"), new ExampleValue("\"" + text + "\""), ValueOrigin.Contract())], nominal.Values().Values);
    }

    private static async Task<List<Example>> DesignAsync(string contract) =>
        [.. ExampleDesigner.Standard().Design(await ReadAsync(contract), Resolution()).Examples.Stream()];

    private static Example Example(List<Example> examples, string name) => Assert.Single(examples, example => example.Name() == name);

    private static ValueResolution Resolution() => ValueResolution.Of(new Seed("4211"), ExamplesMode.Complete, ValueLanguage.French, new SeededDrawSource());

    private static async Task<RestContract> ReadAsync(string contract) =>
        await new OpenApiContractReader().ReadAsync(new ContractDocument("orders.yaml", contract), TestContext.Current.CancellationToken);

    private static string Contract(string parameters, string body = "deprecated: false") => $$"""
        openapi: 3.0.3
        info: {title: Orders, version: "1.0"}
        paths:
          /orders:
            get:
              parameters: [{{parameters}}]
              {{body}}
              responses:
                "200": {description: ok}
                "400": {description: invalid, content: {application/json: {}, application/problem+json: {}
                }
              }
        """;
}
