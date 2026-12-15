using System.Text.Json.Nodes;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Draws;
using Foundry.Infrastructure.OpenApi;

namespace Foundry.UnitTest.DesignAdapters;

/// <summary>
/// What a required property no rank of PRD §9 resolves becomes (#615, <c>generators.required</c> v1), on contracts read by the
/// real reader: a boolean drawn from the seed and an error's code from its status, both noted to review, an identifier
/// numbered after its name and noted generic, anything else left out and noted to complete, a required name without schema and the element of a required array no rank
/// resolves included; an optional property is left out in silence, as before.
/// </summary>
public sealed class RequiredPropertiesTests
{
    private const string Required = "generators.required v1";
    private static readonly string[] Booleans = ["true", "false"];

    [Fact]
    public async Task ARequiredBooleanTakesOneOfItsTwoValuesFromTheSeedNotedToReview_AnOptionalOneStaysOut()
    {
        var example = await Nominal(Response("200", "[flag]", "flag: {type: boolean}, other: {type: boolean}"), ExamplesMode.Complete);

        Assert.Contains(Body(example)["flag"]!.ToJsonString(), Booleans);
        Assert.Null(Body(example)["other"]);
        Assert.Equal(Required, Origin(example, "response.body.flag"));
        Assert.Equal([new ValueNote(new ValuePath("response.body.flag"), "DeducedValueToReview")], example.Values().Notes);
    }

    /// <summary>The value the seed draws, pinned: seed 4211 of the scenarios and one that draws the other value.</summary>
    [Theory]
    [InlineData("4211", "true")]
    [InlineData("3", "false")]
    public async Task TheSeedDrawsTheSameBooleanEachTimeAndAnotherSeedTheOtherValue(string seed, string drawn)
    {
        var contract = Response("200", "[flag]", "flag: {type: boolean}");

        Assert.Equal(drawn, Body(await Nominal(contract, ExamplesMode.Complete, seed))["flag"]!.ToJsonString());
        Assert.Equal(drawn, Body(await Nominal(contract, ExamplesMode.Complete, seed))["flag"]!.ToJsonString());
    }

    // #626: only the error responses a request of the contract reaches are designed (an unknown identifier, a request
    // without its credential); ErrorCodesTests names the code of every other status.
    [Theory]
    [InlineData("404", "NOT_FOUND")]
    [InlineData("401", "UNAUTHORIZED")]
    [InlineData("403", "FORBIDDEN")]
    public async Task TheRequiredCodeOfADeclaredErrorIsTheCodeOfItsStatusNotedToReview(string status, string code)
    {
        var example = await Error(status, "code: {type: string}");

        Assert.Equal(code, (string?)Body(example)["code"]);
        Assert.Equal(Required, Origin(example, "response.body.code"));
        Assert.Equal([new ValueNote(new ValuePath("response.body.code"), "DeducedValueToReview")], example.Values().Notes);
    }

    [Theory]
    [InlineData("200", "code: {type: string}")]
    [InlineData("404", "code: {type: string, maxLength: 3}")]
    [InlineData("404", "reason: {type: string}")]
    public async Task ACodeNoStatusGivesIsLeftToComplete(string status, string property)
    {
        var name = property[..property.IndexOf(':', StringComparison.Ordinal)];
        var example = status == "200"
            ? await Nominal(Response(status, "[" + name + "]", property), ExamplesMode.Complete)
            : await Error(status, property);

        Assert.Null(Body(example)[name]);
        Assert.Equal([new ValueNote(new ValuePath("response.body." + name), "RequiredValueToComplete")], example.Values().Notes);
    }

    [Fact]
    public async Task ARequiredCodeOfARequestBodyAnswersNoStatus()
    {
        var example = await Nominal(Contracts.Of("3.0.3", """
              /claims:
                post:
                  requestBody:
                    content:
                      application/json:
                        schema: {type: object, required: [code], properties: {code: {type: string}}}
                  responses:
                    "404": {description: none}
                    "201": {description: created}
            """), ExamplesMode.Complete);

        Assert.Equal("{}", example.Request().Body!.Json);
        Assert.Equal([new ValueNote(new ValuePath("request.body.code"), "RequiredValueToComplete")], example.Values().Notes);
    }

    [Theory]
    [InlineData("id")]
    [InlineData("ID")]
    [InlineData("claimId")]
    [InlineData("claimID")]
    [InlineData("claim_id")]
    [InlineData("claim-id")]
    [InlineData("claim2Id")]
    public async Task ARequiredIdentifierIsNumberedAfterItsNameAndNotedGeneric(string name)
    {
        var example = await Nominal(Response("200", "[\"" + name + "\"]", "\"" + name + "\": {type: string}"), ExamplesMode.RequiredOnly);

        Assert.Equal(name + "-1", (string?)Body(example)[name]);
        Assert.Equal(Required, Origin(example, "response.body." + name));
        Assert.Equal([new ValueNote(new ValuePath("response.body." + name), "GenericPlaceholder")], example.Values().Notes);
    }

    [Theory]
    [InlineData("paid", "{type: string}")]
    [InlineData("idea", "{type: string}")]
    [InlineData("CLAIMID", "{type: string}")]
    [InlineData("claimId", "{type: string, maxLength: 4}")]
    public async Task ARequiredFieldThatIsNoIdentifierOrRefusesTheNumberIsLeftToComplete(string name, string schema)
    {
        var example = await Nominal(Response("200", "[" + name + "]", name + ": " + schema), ExamplesMode.Complete);

        Assert.Null(Body(example)[name]);
        Assert.Equal([new ValueNote(new ValuePath("response.body." + name), "RequiredValueToComplete")], example.Values().Notes);
    }

    [Fact]
    public async Task ARequiredNameWithoutSchemaUnderPropertiesIsLeftToComplete()
    {
        var example = await Nominal(Response("200", "[flag, ghost]", "flag: {type: boolean}"), ExamplesMode.Complete);

        Assert.Null(Body(example)["ghost"]);
        Assert.Contains(new ValueNote(new ValuePath("response.body.ghost"), "RequiredValueToComplete"), example.Values().Notes);
    }

    [Fact]
    public async Task ARequiredNameWithoutSchemaTakesTheValueTheContractExampleGivesIt()
    {
        var example = await Nominal(Contracts.Of("3.0.3", """
              /claims:
                get:
                  responses:
                    "200":
                      description: found
                      content:
                        application/json:
                          schema:
                            type: object
                            required: [flag, ghost]
                            properties: {flag: {type: boolean}}
                            example: {flag: true, ghost: boo}
            """), ExamplesMode.Complete);

        Assert.Equal("boo", (string?)Body(example)["ghost"]);
        Assert.Empty(example.Values().Notes);
    }

    [Fact]
    public async Task TheElementOfARequiredArrayNoRankResolvesIsLeftToComplete_AnOptionalArrayStaysEmptyInSilence()
    {
        var example = await Nominal(
            Response("200", "[tags]", "tags: {type: array, items: {type: string}}, labels: {type: array, items: {type: string}}"),
            ExamplesMode.Complete);

        Assert.Equal("[]", Body(example)["tags"]!.ToJsonString());
        Assert.Equal("[]", Body(example)["labels"]!.ToJsonString());
        Assert.Equal([new ValueNote(new ValuePath("response.body.tags[0]"), "RequiredValueToComplete")], example.Values().Notes);
    }

    [Fact]
    public async Task AnOptionalTextNoRankResolvesStaysOutInSilence()
    {
        var example = await Nominal(Response("200", "[]", "type: {type: string}"), ExamplesMode.Complete);

        Assert.Equal("{}", Body(example).ToJsonString());
        Assert.Empty(example.Values().Notes);
    }

    private static async Task<Example> Nominal(ContractDocument document, ExamplesMode mode, string seed = "4211") =>
        (await Design(document, mode, seed)).Single(example => example.Name() == "nominal");

    private static async Task<Example> Error(string status, string property) =>
        (await Design(Response(status, "[" + property[..property.IndexOf(':', StringComparison.Ordinal)] + "]", property), ExamplesMode.Complete))
            .Single(example => example.Name() == "declared-error-" + status);

    private static async Task<IReadOnlyList<Example>> Design(ContractDocument document, ExamplesMode mode, string seed = "4211")
    {
        var contract = await new OpenApiContractReader().ReadAsync(document, TestContext.Current.CancellationToken);
        var resolution = ValueResolution.Of(new Seed(seed), mode, ValueLanguage.French, new DigestDrawSource());
        return [.. ExampleDesigner.Standard().Design(contract, resolution).Examples.Stream()];
    }

    /// <summary>
    /// A <c>GET /claims</c> whose response of that status has an object body with these properties; for an error, a secured
    /// <c>GET /claims/{claimId}</c> beside a 200, so that an unknown identifier reaches its 404 and a request without its
    /// credential its 401, else its 403 (#626).
    /// </summary>
    private static ContractDocument Response(string status, string required, string properties)
    {
        var lines = new List<string> { "  /claims:", "    get:", "      responses:" };
        if (status != "200")
        {
            lines =
            [
                "  /claims/{claimId}:", "    get:", "      security: [{bearer: []}]",
                "      parameters: [{name: claimId, in: path, required: true, schema: {type: string}}]", "      responses:",
                "        \"200\": {description: found}",
            ];
        }

        lines.Add("        \"" + status + "\":");
        lines.Add("          description: answer");
        lines.Add("          content:");
        lines.Add("            application/json:");
        lines.Add("              schema: {type: object, required: " + required + ", properties: {" + properties + "}}");
        lines.AddRange(["components:", "  securitySchemes:", "    bearer: {type: http, scheme: bearer}"]);
        return Contracts.Of("3.0.3", string.Join("\n", lines) + "\n");
    }

    private static JsonNode Body(Example example) => JsonNode.Parse(example.Response().Payload!.Body!.Json)!;

    private static string Origin(Example example, string path) =>
        example.Values().Values.Single(trace => trace.Path.Text == path).Origin().Source;
}
