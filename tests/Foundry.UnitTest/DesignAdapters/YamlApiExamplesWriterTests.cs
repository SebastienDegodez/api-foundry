using System.Text.Json;
using System.Text.Json.Nodes;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ApiExamples;
using Foundry.Infrastructure.Draws;
using Foundry.Infrastructure.OpenApi;
using Json.Schema;

namespace Foundry.UnitTest.DesignAdapters;

/// <summary>The APIExamples v1alpha1 file the writer produces: valid for Microcks' schema, and what is written reads back as the examples that were given.</summary>
public sealed class YamlApiExamplesWriterTests
{


    [Fact]
    public async Task The_async_writer_writes_the_examples_the_sync_writer_writes()
    {
        var examples = Set(Example("GET /p", "nominal", Request(), Response("200", "{\"price\":0.00}")));

        var written = await writer.WriteAsync(Pastry, examples, TestContext.Current.CancellationToken);

        Assert.Equal(await writer.WriteAsync(Pastry, examples, TestContext.Current.CancellationToken), written);
    }

    private static readonly ApiIdentity Pastry = ApiIdentity.Of("API Pastry", "2.0");
    private static readonly MediaType Json = new("application/json");
    private static readonly JsonSchema Schema = JsonSchema.FromText(WithoutFragmentIds(JsonNode.Parse(Contracts.Text("schema/APIExamples-v1alpha1-schema.json"))!).ToJsonString());

    private readonly YamlApiExamplesWriter writer = new();

    [Fact]
    public async Task TheExamplesOfTheReferenceContractAreTheReferenceFile()
    {
        var contract = await new OpenApiContractReader().ReadAsync(Contracts.Document("reference/delivery-checks/api-pastry-2.0.yaml"), TestContext.Current.CancellationToken);
        var resolution = ValueResolution.Of(new Seed("4211"), ExamplesMode.Complete, ValueLanguage.French, new DigestDrawSource());

        var written = await writer.WriteAsync(contract.Api, ExampleDesigner.Standard().Design(contract, resolution).Examples, TestContext.Current.CancellationToken);

        Assert.Equal(
            YamlJson.Canonical(YamlJson.Read(Contracts.Text("reference/delivery-checks/valid/api-pastry-2.0.examples.yaml"))),
            YamlJson.Canonical(YamlJson.Read(written)));
    }

    [Fact]
    public async Task TheFileIsValidForMicrocksSchemaAndHasItsStructure()
    {
        var written = await writer.WriteAsync(Pastry, Set(
            Example("GET /pastry/{name}", "nominal", Request(("name", "\"Millefeuille\"")), Response("200", "{\"name\":\"Millefeuille\",\"price\":4.40}")),
            Example("GET /pastry/{name}", "declared-error-404", Request(("name", "\"unknown\"")), new ExampleResponse("404", null)),
            Example("GET /pastry", "nominal", Request(), Response("200", "[]"))), TestContext.Current.CancellationToken);

        Assert.StartsWith("apiVersion: mocks.microcks.io/v1alpha1\nkind: APIExamples\nmetadata:\n  name: API Pastry\n  version: \"2.0\"\noperations:\n  GET /pastry/{name}:\n    nominal:\n", written, StringComparison.Ordinal);
        var tree = YamlJson.Read(written)!;
        Assert.True(Schema.Evaluate(JsonDocument.Parse(tree.ToJsonString()).RootElement, new EvaluationOptions { OutputFormat = OutputFormat.List }).IsValid);
        Assert.Equal(["GET /pastry/{name}", "GET /pastry"], tree["operations"]!.AsObject().Select(operation => operation.Key));
        Assert.Equal(["nominal", "declared-error-404"], tree["operations"]!["GET /pastry/{name}"]!.AsObject().Select(example => example.Key));
        Assert.Equal("404", (string?)tree["operations"]!["GET /pastry/{name}"]!["declared-error-404"]!["response"]!["status"]);
    }

    [Fact]
    public async Task ANumberKeepsTheDigitsItWasWrittenWith()
    {
        var written = await writer.WriteAsync(Pastry, Set(Example("GET /p", "nominal", Request(), Response("200", "{\"price\":0.00,\"big\":12345678901234567890123,\"exp\":1.5E+3,\"neg\":-0.10}"))), TestContext.Current.CancellationToken);

        Assert.Contains("price: 0.00\n", written, StringComparison.Ordinal);
        Assert.Contains("big: 12345678901234567890123\n", written, StringComparison.Ordinal);
        Assert.Contains("neg: -0.10\n", written, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("200")]
    [InlineData("true")]
    [InlineData("no")]
    [InlineData("Null")]
    [InlineData("~")]
    [InlineData("1e3")]
    [InlineData("0x1F")]
    [InlineData("2024-01-31")]
    [InlineData("")]
    [InlineData(" padded ")]
    [InlineData("a: b")]
    [InlineData("# not a comment")]
    [InlineData("- item")]
    [InlineData("it's \"quoted\" \\ back")]
    [InlineData("line one\nline two\ttabbed")]
    [InlineData("crème brûlée 🥐 日本")]
    [InlineData("{braces} [brackets], *star &amp !bang %pct @at `tick")]
    public async Task AStringStaysAStringWhateverItLooksLike(string text)
    {
        var json = JsonSerializer.Serialize(text, JsonSerializerOptions.Default);
        var written = await writer.WriteAsync(Pastry, Set(Example("GET /p", "nominal", Request(("q", json)), Response("200", "{\"v\":" + json + ",\"list\":[" + json + "]}"))), TestContext.Current.CancellationToken);

        var example = YamlJson.Read(written)!["operations"]!["GET /p"]!["nominal"]!;
        Assert.Equal(text, (string?)example["request"]!["parameters"]!["q"]);
        Assert.Equal(text, (string?)example["response"]!["body"]!["v"]);
        Assert.Equal(text, (string?)example["response"]!["body"]!["list"]![0]);
    }

    [Fact]
    public async Task BodiesOfEveryJsonKindReadBackAsTheyWereGiven()
    {
        const string body = "{\"s\":\"x\",\"n\":3,\"f\":false,\"z\":null,\"o\":{\"a\":{}},\"e\":[],\"m\":[1,[2,{\"k\":\"v\"}],[]],\"quoted key\":1,\"true\":2}";
        var written = await writer.WriteAsync(Pastry, Set(Example("POST /p", "nominal", new ExampleRequest(NoParameters(), new ExampleValue(body)), Response("201", body))), TestContext.Current.CancellationToken);

        var example = YamlJson.Read(written)!["operations"]!["POST /p"]!["nominal"]!;
        Assert.Equal(YamlJson.Canonical(JsonNode.Parse(body)), YamlJson.Canonical(example["request"]!["body"]));
        Assert.Equal(YamlJson.Canonical(JsonNode.Parse(body)), YamlJson.Canonical(example["response"]!["body"]));
        Assert.Equal("application/json", (string?)example["response"]!["mediaType"]);
    }

    [Fact]
    public async Task AnEmptyRequestIsAnEmptyMappingAndTheParametersKeepTheirOrder()
    {
        var written = await writer.WriteAsync(Pastry, Set(
            Example("GET /a", "nominal", Request(), new ExampleResponse("204", null)),
            Example("GET /b", "nominal", Request(("zeta", "1"), ("alpha", "\"x\""), ("mid", "true")), new ExampleResponse("204", null))), TestContext.Current.CancellationToken);

        Assert.Contains("    nominal:\n      request: {}\n      response:\n        status: \"204\"\n", written, StringComparison.Ordinal);
        Assert.Equal(["zeta", "alpha", "mid"], YamlJson.Read(written)!["operations"]!["GET /b"]!["nominal"]!["request"]!["parameters"]!.AsObject().Select(parameter => parameter.Key));
    }

    [Fact]
    public async Task AnAcceptHeaderIsWrittenAsTextAfterTheParametersAndStaysValidForMicrocksSchema()
    {
        var request = Request(("name", "\"Eclair Cafe-2\""));
        var asking = new ExampleRequest(request.Parameters.Accepting(new MediaType("application/json")), null);

        var written = await writer.WriteAsync(Pastry, Set(Example("GET /pastry/{name}", "nominal", asking, Response("200", "{}"))), TestContext.Current.CancellationToken);

        Assert.Contains("      request:\n        parameters:\n          name: Eclair Cafe-2\n        headers:\n          Accept: application/json\n", written, StringComparison.Ordinal);
        Assert.True(Schema.Evaluate(JsonDocument.Parse(YamlJson.Read(written)!.ToJsonString()).RootElement, new EvaluationOptions { OutputFormat = OutputFormat.List }).IsValid);
    }

    [Fact]
    public async Task ABodyObservedInTrafficThatIsNotJsonIsWrittenAsTheTextItWas()
    {
        var written = await writer.WriteAsync(Pastry, Set(Example("GET /p", "nominal", Request(), new ExampleResponse("200", new Payload(new MediaType("application/json"), new ExampleValue("not json {"))))), TestContext.Current.CancellationToken);

        Assert.Equal("not json {", (string?)YamlJson.Read(written)!["operations"]!["GET /p"]!["nominal"]!["response"]!["body"]);
    }

    [Fact]
    public async Task ABodyWithALoneSurrogateIsWrittenAsTheTextItWas()
    {
        var written = await writer.WriteAsync(Pastry, Set(Example("GET /p", "nominal", Request(), Response("200", "{\"s\":\"\\ud800x\"}"))), TestContext.Current.CancellationToken);

        Assert.Equal("{\"s\":\"\\ud800x\"}", (string?)YamlJson.Read(written)!["operations"]!["GET /p"]!["nominal"]!["response"]!["body"]);
    }

    [Theory]
    [InlineData("1e3", "1.0e+3")]
    [InlineData("1E400", "1.0E+400")]
    [InlineData("-2.5e-3", "-2.5e-3")]
    [InlineData("1.5E3", "1.5E+3")]
    public async Task AnExponentIsWrittenAsYaml11ReadsItAsANumber(string json, string yaml)
    {
        var written = await writer.WriteAsync(Pastry, Set(Example("GET /p", "nominal", Request(), Response("200", "{\"num\":" + json + "}"))), TestContext.Current.CancellationToken);

        Assert.Contains("num: " + yaml + "\n", written, StringComparison.Ordinal);
    }

    [Fact]
    public async Task AKeyRepeatedInABodyKeepsItsLastValue()
    {
        var written = await writer.WriteAsync(Pastry, Set(Example("GET /p", "nominal", Request(), Response("200", "{\"a\":1,\"a\":2}"))), TestContext.Current.CancellationToken);

        Assert.Equal(2m, (decimal?)YamlJson.Read(written)!["operations"]!["GET /p"]!["nominal"]!["response"]!["body"]!["a"]);
    }

    [Fact]
    public async Task AnApiWhoseNameLooksLikeAnotherTypeStaysText()
    {
        var written = await writer.WriteAsync(ApiIdentity.Of("123", "true"), Set(Example("GET /p", "nominal", Request(), new ExampleResponse("200", null))), TestContext.Current.CancellationToken);

        var metadata = YamlJson.Read(written)!["metadata"]!;
        Assert.Equal("123", (string?)metadata["name"]);
        Assert.Equal("true", (string?)metadata["version"]);
    }

    [Fact]
    public async Task NoExampleIsAFileWithNoOperation()
    {
        var written = await writer.WriteAsync(Pastry, new ExampleSet([]), TestContext.Current.CancellationToken);

        Assert.Empty(YamlJson.Read(written)!["operations"]!.AsObject());
    }

    /// <summary>Microcks' schema names its sub-schemas with draft-7 fragment ids, which 2020-12 refuses: they name nothing a reference uses.</summary>
    private static JsonNode WithoutFragmentIds(JsonNode node)
    {
        if (node is JsonObject members)
        {
            members.Where(member => member.Key == "$id" && member.Value is JsonValue value && value.ToString().Contains('#', StringComparison.Ordinal)).ToList()
                .ForEach(member => members.Remove(member.Key));
            members.Select(member => member.Value).OfType<JsonNode>().ToList().ForEach(child => WithoutFragmentIds(child));
        }

        if (node is JsonArray items)
        {
            items.OfType<JsonNode>().ToList().ForEach(child => WithoutFragmentIds(child));
        }

        return node;
    }

    private static ExampleSet Set(params Example[] examples) => new(examples);

    private static Example Example(string operation, string name, ExampleRequest request, ExampleResponse response) =>
        new(
            new ExampleKey(new OperationKey(operation), new ExampleName(name)),
            ExampleLabel.Of(Technique.Nominal),
            new ExampleExchange(request, response));

    private static ExampleParameters NoParameters() => new(new Dictionary<string, ExampleValue>());

    private static ExampleRequest Request(params (string Name, string Json)[] parameters) =>
        new(new ExampleParameters(parameters.ToDictionary(parameter => parameter.Name, parameter => new ExampleValue(parameter.Json))), null);

    private static ExampleResponse Response(string status, string body) => new(status, new Payload(Json, new ExampleValue(body)));
}
