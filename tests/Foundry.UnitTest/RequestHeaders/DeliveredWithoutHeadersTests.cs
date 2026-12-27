using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.OpenApi;
using Foundry.UnitTest.Design;

namespace Foundry.UnitTest.RequestHeaders;

/// <summary>
/// The dispatch of an operation whose examples in place were delivered before the generation sent the headers (#965): the rule
/// it would have had without them, and never the negative of a header a call may well send.
/// </summary>
public sealed class DeliveredWithoutHeadersTests
{
    private const string Path = "GET /orders/{orderId}";

    [Fact]
    public async Task TheHeaderTheNominalInPlaceDoesNotSendIsLeftOutOfTheRuleAndItsNegativeOfTheFiles()
    {
        var (plan, design) = await PlanAsync(new Delivered("nominal", []));

        Assert.Equal(["nominal", "negative-required-X-B", "declared-error-404"], Names(plan.Delivered(design)));
        Assert.Equal(["negative-required-X-A"], plan.Unreachable().Select(found => found.Example.Example.Value));
        Assert.Equal(
            [
                "when header X-B is missing → \"negative-required-X-B\"",
                "when path orderId is one of \"orderId-1\" → \"nominal\"",
                "otherwise → \"declared-error-404\"",
            ],
            Assert.Single(plan.Written()).Description());
    }

    [Fact]
    public async Task AnyExampleInPlaceWithoutTheHeaderIsEnough()
    {
        var (plan, design) = await PlanAsync(new Delivered("declared-error-404", []));

        Assert.DoesNotContain("negative-required-X-A", Names(plan.Delivered(design)));
        Assert.DoesNotContain(Assert.Single(plan.Written()).Description(), line => line.Contains("X-A", StringComparison.Ordinal));
    }

    [Fact]
    public async Task TheExamplesInPlaceThatSendTheHeaderKeepItsNegative()
    {
        var (plan, design) = await PlanAsync(new Delivered("nominal", ["x-a"]), new Delivered("negative-required-X-A", []));

        Assert.Equal(Names(design), Names(plan.Delivered(design)));
        Assert.Empty(plan.Unreachable());
        Assert.Contains("when header x-a is missing → \"negative-required-X-A\"", Assert.Single(plan.Written()).Description());
    }

    private static List<string> Names(ExampleDesign design) => [.. design.Examples.Stream().Select(example => example.Name())];

    private static async Task<(DispatchPlan Plan, ExampleDesign Design)> PlanAsync(params Delivered[] delivered)
    {
        var contract = await new OpenApiContractReader().ReadAsync(new ContractDocument("orders.yaml", Contract), TestContext.Current.CancellationToken);
        var design = ExampleDesigner.Standard().Design(contract, ValueResolution.Of(new Seed("4211"), ExamplesMode.Complete, ValueLanguage.French, new SeededDrawSource()));
        return (DispatchPlan.Of(contract, design.Examples, new ApiMetadataFolder([]) { InPlace = [.. delivered.Select(example => example.InPlace(design))] }), design);
    }

    private const string Contract = """
        openapi: 3.0.3
        info: {title: Orders, version: "1.0"}
        paths:
          /orders/{orderId}:
            get:
              parameters:
                - {name: orderId, in: path, required: true, schema: {type: string}}
                - {name: X-A, in: header, required: true, schema: {type: string}, example: a}
                - {name: X-B, in: header, required: true, schema: {type: string}, example: b}
              responses:
                "200": {description: ok}
                "400": {description: invalid}
                "404": {description: unknown}
        """;

    /// <summary>An example in place, as generated but for the header <c>X-A</c>, sent under the names given.</summary>
    private sealed record Delivered(string Name, IReadOnlyList<string> XA)
    {
        internal ExampleInPlace InPlace(ExampleDesign design)
        {
            var generated = design.Examples.Stream().Single(example => example.Name() == Name);
            var parameters = new Dictionary<string, ExampleValue>();
            generated.Request().Parameters.ForEach(parameters.Add);
            var headers = XA.ToDictionary(name => name, _ => "a");
            headers["X-B"] = "b";
            return new ExampleInPlace(
                new ExampleKey(new OperationKey(Path), new ExampleName(Name)),
                new ExampleExchange(new ExampleRequest(new ExampleParameters(parameters, headers), null), new ExampleResponse(generated.Response().Status, null)));
        }
    }
}
