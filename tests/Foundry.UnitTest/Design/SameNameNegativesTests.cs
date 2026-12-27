using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.OpenApi;

namespace Foundry.UnitTest.Design;

/// <summary>
/// The negatives of an operation whose required query parameter and required body field have the same name: each one keeps a
/// name of its own, and leaves out what it says.
/// </summary>
public sealed class SameNameNegativesTests
{
    [Fact]
    public async Task AParameterAndABodyFieldOfTheSameNameGetOneNegativeEach()
    {
        var examples = await DesignAsync("currency");

        Assert.Equal(["negative-required-query-currency", "negative-required-currency"], NegativeNames(examples));
        Assert.Equal((false, true), Sends(examples, "negative-required-query-currency"));
        Assert.Equal((true, false), Sends(examples, "negative-required-currency"));
    }

    [Theory]
    [InlineData("currency, query-currency", "negative-required-query-currency, negative-required-query-query-currency, negative-required-currency")]
    [InlineData("query-currency, currency", "negative-required-query-currency, negative-required-query-query-currency, negative-required-currency")]
    [InlineData("country", "negative-required-country, negative-required-currency")]
    public async Task EachNegativeHasANameOfItsOwnWhateverTheParametersAreCalled(string parameters, string names) =>
        Assert.Equal(names.Split(", "), NegativeNames(await DesignAsync(parameters.Split(", "))));

    private static IEnumerable<string> NegativeNames(IEnumerable<Example> examples) =>
        examples.Select(example => example.Name()).Where(name => name.StartsWith("negative-required", StringComparison.Ordinal));

    /// <summary>Whether this example sends the query parameter, and the field of its body.</summary>
    private static (bool Parameter, bool Field) Sends(IEnumerable<Example> examples, string name)
    {
        var request = Assert.Single(examples, example => example.Name() == name).Request();
        var sent = new List<string>();
        request.Parameters.ForEach((parameter, _) => sent.Add(parameter));
        return (sent.Contains("currency"), request.Body!.Json.Contains("currency", StringComparison.Ordinal));
    }

    private static async Task<List<Example>> DesignAsync(params string[] parameters)
    {
        var contract = await new OpenApiContractReader().ReadAsync(new ContractDocument("payments.yaml", Contract(parameters)), TestContext.Current.CancellationToken);
        var resolution = ValueResolution.Of(new Seed("4211"), ExamplesMode.Complete, ValueLanguage.French, new SeededDrawSource());
        return [.. ExampleDesigner.Standard().Design(contract, resolution).Examples.Stream()];
    }

    private static string Contract(IEnumerable<string> parameters) => """
        openapi: 3.0.3
        info: {title: Payments, version: "1.0"}
        paths:
          /payments:
            post:
              parameters: [PARAMETERS]
              requestBody:
                content:
                  application/json:
                    schema: {type: object, required: [currency], properties: {currency: {type: string, example: USD}}}
              responses:
                "201": {description: created}
                "400": {description: invalid}
        """.Replace("PARAMETERS", string.Join(", ", parameters.Select(Declared)), StringComparison.Ordinal);

    private static string Declared(string name) => "{name: " + name + ", in: query, required: true, schema: {type: string}, example: EUR}";
}
