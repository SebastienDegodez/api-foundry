using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.UnitTest.Design;

namespace Foundry.UnitTest.RequestHeaders;

/// <summary>
/// What routes an example whose request differs by a header (#965): the missing header alone for the negative that leaves it out,
/// never the value of a declared one for a negative, and every difference for any other example or a header a person added.
/// </summary>
public sealed class HeaderRoutingTests
{
    private static readonly OperationKey Read = new("GET /orders/{orderId}");

    [Fact]
    public void ANegativeThatLeavesOnlyAHeaderOutIsRoutedByItAloneBeforeTheOthers()
    {
        Assert.Equal(
            [
                "when header X-Key is missing → \"negative-required-X-Key\"",
                "when path orderId is one of \"2\" → \"negative-type\"",
                "otherwise → \"nominal\"",
            ],
            Rule(
                Of(Technique.Nominal, "nominal", "1", ("X-Key", "k")),
                Of(Technique.ConstraintNegative, "negative-type", "2", ("X-Key", "k")),
                Of(Technique.ConstraintNegative, "negative-required-X-Key", "3")));
    }

    [Fact]
    public void AnExampleThatIsNoNegativeKeepsThePathItIsReachedBy()
    {
        Assert.Equal(
            ["when path orderId is one of \"2\" and header X-Key is missing → \"state open\"", "otherwise → \"nominal\""],
            Rule(Of(Technique.Nominal, "nominal", "1", ("X-Key", "k")), Of(Technique.StateTransitions, "state open", "2")));
    }

    [Fact]
    public void ANegativeIsNeverRoutedByTheValueOfADeclaredHeaderButByTheOneAPersonAdded()
    {
        Assert.Equal(
            [
                "when path orderId is one of \"2\" → \"negative-type\"",
                "when path orderId is one of \"3\" and header X-Desk is one of \"north\" → \"negative-format\"",
                "when path orderId is one of \"4\" and header X-Key is one of \"k\" → \"boundary\"",
                "otherwise → \"nominal\"",
            ],
            Rule(
                Of(Technique.Nominal, "nominal", "1"),
                Of(Technique.ConstraintNegative, "negative-type", "2", ("x-key", "k")),
                Of(Technique.ConstraintNegative, "negative-format", "3", ("X-Desk", "north")),
                Of(Technique.BoundaryValues, "boundary", "4", ("X-Key", "k"))));
    }

    private static IReadOnlyList<string> Rule(params Example[] examples)
    {
        var parameters = new OrderedDictionary<string, SchemaSpecification> { ["orderId"] = Schemas.Scalar("string") };
        var requirements = new RequestRequirements(["orderId"], null)
        {
            Headers = new HeaderSpecifications(new Dictionary<string, SchemaSpecification> { ["X-Key"] = Schemas.Scalar("string") }, ["X-Key"]),
        };
        var request = new RequestSpecification(new ParameterSpecifications(parameters, new Dictionary<string, IReadOnlyList<ExampleValue>>(), requirements), null);
        var operation = new ContractOperation(Read, new OperationSpecification(request, new ResponseSpecifications([ContentResponse.Of("200", null)])));
        return DispatchDeduction.Of(new OperationExamples(operation, [.. examples]))!.Description();
    }

    private static Example Of(Technique technique, string name, string orderId, params (string Name, string Value)[] headers) =>
        new(
            new ExampleKey(Read, new ExampleName(name)),
            ExampleLabel.Of(technique),
            new ExampleExchange(
                new ExampleRequest(
                    new ExampleParameters(
                        new Dictionary<string, ExampleValue> { ["orderId"] = new("\"" + orderId + "\"") },
                        headers.ToDictionary(header => header.Name, header => header.Value)),
                    null),
                new ExampleResponse(technique == Technique.ConstraintNegative ? "400" : "200", null)),
            ValueTraces.None());
}
