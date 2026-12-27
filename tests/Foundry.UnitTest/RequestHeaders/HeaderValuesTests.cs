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
    [InlineData("x_channel", "web", true)]
    [InlineData("x_channel", "fax", false)]
    [InlineData("other", "fax", true)]
    public async Task AScenarioGivesAHeaderItsValueNotedWhenTheContractRejectsIt(string cell, string value, bool valid)
    {
        var contract = await ReadAsync(Contract("{name: X-Channel, in: header, schema: {type: string, pattern: '^(web|app)$'}}, {name: X-Tags, in: header, schema: {type: array, items: {type: string}}}"));
        var scenario = Scenario.Of("features/orders.feature", "Lire", [], [], new ScenarioRows([new OrderedDictionary<string, string> { [cell] = value, ["X-Tags"] = "t" }]));
        var link = new ScenarioLink(scenario, Read, LinkOrigin.Tag, new Dictionary<string, string>());

        var example = Assert.Single(ScenarioExampleDesigner.Design(contract, new ScenarioCoverage([link], [], []), Resolution()).Stream());

        Assert.Equal(valid, example.IsValid());
        Assert.Equal(cell == "x_channel" ? value : example.Request().Parameters.Header("X-Channel"), example.Request().Parameters.Header("X-Channel"));
        Assert.Equal(valid ? [] : [new ValueNote(new ValuePath("request.headers.X-Channel"), "OutsideContract")], example.Values().Notes);
    }

    [Fact]
    public async Task ANegativeOfTheBodyIsRoutedByItsBodyWhenTheNominalInPlaceSendsNoHeader()
    {
        var contract = await ReadAsync(Contract("{name: x-key, in: header, required: true, example: k}", "requestBody: {content: {application/json: {schema: {type: object, required: [ref], properties: {ref: {type: integer, example: 1}}}}}}"));
        var examples = ExampleDesigner.Standard().Design(contract, Resolution()).Examples;
        var delivered = new ExampleInPlace(
            new ExampleKey(Read, new ExampleName("nominal")),
            new ExampleExchange(new ExampleRequest(new ExampleParameters(new Dictionary<string, ExampleValue>()), new ExampleValue("{\"ref\":1}")), new ExampleResponse("200", null)));

        var plan = DispatchPlan.Of(contract, examples, new ApiMetadataFolder([]) { InPlace = [delivered] });

        Assert.Equal(["negative-required-x-key"], plan.Unreachable().Select(found => found.Example.Example.Value));
        Assert.Empty(plan.Written());
        Assert.Equal(new ExampleName("negative-required-ref"), Dispatch(contract, examples, delivered).Reached(new Sent("other", null)));
    }

    private static DeducedDispatch Dispatch(RestContract contract, ExampleSet examples, ExampleInPlace nominal) =>
        DispatchDeduction.Of(new OperationExamples(contract.Operation(Read)!, [.. examples.Stream().Select(example => example.Name() == "nominal" ? nominal.InPlaceOf(example) : example)]))!;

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

    /// <summary>A request that sends that header whatever its name, and a body without the field a negative leaves out.</summary>
    private sealed record Sent(string HeaderText, string? Field) : IDispatchValueVisitor<string?>
    {
        public string? Body(BodyValue value) => Field;

        public string? Path(PathValue value) => null;

        public string? Query(QueryValue value) => null;

        public string? Header(HeaderValue value) => HeaderText;
    }
}
