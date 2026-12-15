using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Draws;
using Foundry.Infrastructure.OpenApi;

namespace Foundry.UnitTest.DesignAdapters;

/// <summary>
/// What Microcks dispatches on (#615), on contracts read by the real reader: an example asks by <c>Accept</c> for the
/// media type it answers when its response declares several, and never takes the value of a path parameter that one of
/// the contract's named examples already gives.
/// </summary>
public sealed class MicrocksDispatchTests
{
    private const string TwoMediaTypes = """
                  content:
                    application/json:
                      schema: {type: object, properties: {name: {type: string}}}
                    text/xml:
                      schema: {type: object, properties: {name: {type: string}}}
        """;

    private const string OneMediaType = """
                  content:
                    application/json:
                      schema: {type: object, properties: {name: {type: string}}}
        """;

    [Fact]
    public async Task EveryExampleOfAResponseDeclaredInSeveralMediaTypesAsksForItsOwn()
    {
        var examples = await Design(Operation("200", TwoMediaTypes, "404", TwoMediaTypes));

        Assert.All(examples, example => Assert.Equal([("Accept", "application/json")], Headers(example)));
        Assert.Contains(examples, example => example.Name() == "declared-error-404");
    }

    [Fact]
    public async Task AResponseDeclaredInOneMediaTypeAsksForNone()
    {
        var examples = await Design(Operation("200", TwoMediaTypes, "404", OneMediaType));

        Assert.Equal([("Accept", "application/json")], Headers(examples.Single(example => example.Name() == "nominal")));
        Assert.Empty(Headers(examples.Single(example => example.Name() == "declared-error-404")));
    }

    [Fact]
    public void ARequestWithoutHeaderSendsNone()
    {
        var parameters = new ExampleParameters(new Dictionary<string, ExampleValue>());

        Assert.False(parameters.SendsHeaders());
        Assert.True(parameters.Accepting(new MediaType("text/xml")).SendsHeaders());
    }

    [Fact]
    public async Task APathParameterTakesNoValueTheNamedExamplesOfTheContractAlreadyGive()
    {
        var nominal = await Nominal("path", "/pastry/{name}");

        Assert.DoesNotContain(nominal, Served);
        Assert.StartsWith("Eclair Cafe", nominal, StringComparison.Ordinal);
    }

    [Fact]
    public async Task AQueryParameterKeepsTheValueOfItsFirstNamedExample()
    {
        Assert.Equal("Eclair Cafe", await Nominal("query", "/pastry"));
    }

    private static readonly string[] Served = ["Eclair Cafe", "Millefeuille"];

    private static async Task<string> Nominal(string place, string path)
    {
        var example = (await Design(Contracts.Of("3.0.3", $$"""
              {{path}}:
                get:
                  parameters:
                    - name: name
                      in: {{place}}
                      required: true
                      schema: {type: string}
                      examples:
                        Eclair Cafe: {value: Eclair Cafe}
                        Eclair Cafe Xml: {value: Eclair Cafe}
                        Millefeuille: {value: Millefeuille}
                  responses:
                    "200": {description: found}
            """))).Single(example => example.Name() == "nominal");
        string? value = null;
        example.Request().Parameters.ForEach((name, parameter) => value = name == "name" ? System.Text.Json.JsonSerializer.Deserialize<string>(parameter.Json) : value);
        return value!;
    }

    // #626: the 404 an unknown name reaches.
    private static ContractDocument Operation(string nominal, string nominalContent, string error, string errorContent) =>
        Contracts.Of("3.0.3", $$$"""
              /pastry/{name}:
                get:
                  parameters:
                    - {name: name, in: path, required: true, schema: {type: string}}
                  responses:
                    "{{{nominal}}}":
                      description: found
            {{{nominalContent}}}
                    "{{{error}}}":
                      description: answer
            {{{errorContent}}}
            """);

    private static async Task<IReadOnlyList<Example>> Design(ContractDocument document)
    {
        var contract = await new OpenApiContractReader().ReadAsync(document, TestContext.Current.CancellationToken);
        var resolution = ValueResolution.Of(new Seed("4211"), ExamplesMode.Complete, ValueLanguage.French, new DigestDrawSource());
        return [.. ExampleDesigner.Standard().Design(contract, resolution).Examples.Stream()];
    }

    private static List<(string Name, string Value)> Headers(Example example)
    {
        var headers = new List<(string, string)>();
        example.Request().Parameters.ForEachHeader((name, value) => headers.Add((name, value)));
        return headers;
    }
}
