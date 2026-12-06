using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Design;

/// <summary>
/// One example per state of the resource a <c>GET</c> reads, with the technique « transitions d'états » (E3.5, §8
/// <c>state.transitions v1</c>). Port of StateExampleDesignerTest.java.
/// </summary>
public sealed class StateExampleDesignerTests
{
    private static readonly MediaType Json = new("application/json");
    private static readonly ValueResolution Resolution = ValueResolution.Of(new Seed("4211"), ExamplesMode.Complete,
        ValueLanguage.French, new SeededDrawSource());
    private static readonly RequestSpecification NoRequest = new(ParameterSpecifications.None(), null);

    private readonly StateExampleDesigner designer = new();

    [Fact]
    public void AReadGivesOneExamplePerStateEachTracedToTheTechnique()
    {
        var examples = Design("GET /orders/{orderId}", Order("status", "PENDING", "PAID", "SHIPPED"));

        Assert.Equal(
            ["state.transitions status PENDING", "state.transitions status PAID", "state.transitions status SHIPPED"],
            examples.Select(example => example.Name()).ToList());
        Assert.Equal(
            [
                "{\"id\":\"ORD-1\",\"status\":\"PENDING\"}", "{\"id\":\"ORD-1\",\"status\":\"PAID\"}",
                "{\"id\":\"ORD-1\",\"status\":\"SHIPPED\"}",
            ],
            examples.Select(Body).ToList());
        Assert.Equal(Technique.StateTransitions, examples[0].Technique());
        // StateTransitionsV1.ALGORITHM (lifecycle thread): its reference, written out.
        Assert.Equal(StateTransitionsV1.Algorithm, examples[0].Algorithm());
        Assert.Equal(
            ["technique state.transitions v1"],
            examples[0].Values().Values.Where(trace => trace.Path.Text == "response.body.status")
                .Select(trace => trace.Origin().Source).ToList());
    }

    [Fact]
    public void AFieldEndingWithStateOrStatusIsAStateFieldAndTheFirstWins()
    {
        Assert.Equal(
            ["state.transitions orderState OPEN", "state.transitions orderState CLOSED"],
            Names(Design("GET /orders", Schemas.Object(
                "orderState", Schemas.Enumerated("string", "\"OPEN\"", "\"CLOSED\""),
                "paymentStatus", Schemas.Enumerated("string", "\"DUE\"")))));
    }

    [Fact]
    public void AnythingElseGivesNoExample()
    {
        Assert.Empty(Design("POST /orders", Order("status", "PENDING", "PAID")));
        Assert.Empty(Design("GET /orders/{orderId}", Order("statusCode", "PENDING", "PAID")));
        Assert.Empty(Design("GET /orders/{orderId}",
            Schemas.Object("id", Schemas.WithExample("string", null, "\"ORD-1\""), "status", Schemas.Scalar("string"))));
        Assert.Empty(Design("GET /orders/{orderId}", Schemas.Object("order", Order("status", "PENDING", "PAID"))));
        Assert.Empty(Design("GET /orders", "404", Order("status", "GONE")));
    }

    [Fact]
    public void AReadWhoseSuccessDeclaresNoBodyGivesNoExample()
    {
        var operation = new ContractOperation(
            new OperationKey("GET /orders/{orderId}"),
            new OperationSpecification(NoRequest, new ResponseSpecifications([new ResponseSpecification("200", (DeclaredContent?)null)])));

        Assert.Empty(designer.Design(operation, Resolution).Examples.Stream());
    }

    [Fact]
    public void AStateTheEnumerationRepeatsGivesOneExample()
    {
        Assert.Equal(
            ["state.transitions status PENDING", "state.transitions status PAID"],
            Names(Design("GET /orders/{orderId}", Order("status", "PENDING", "PAID", "PAID", "PENDING"))));
        Assert.Single(Design("GET /orders", Schemas.Object("status", Schemas.Enumerated("integer", "1", "1"))));
    }

    [Fact]
    public void AtMostOneHundredStates()
    {
        var states = Enumerable.Range(0, 101).Select(index => "\"S" + index + "\"").ToArray();

        var examples = Design("GET /orders", Schemas.Object("status", Schemas.Enumerated("string", states)));

        Assert.Equal(ContractOperation.MostStates, examples.Count);
        Assert.Equal("state.transitions status S99", examples[^1].Name());
    }

    private List<Example> Design(string key, SchemaSpecification body) => Design(key, "200", body);

    private List<Example> Design(string key, string status, SchemaSpecification body) =>
        [.. designer.Design(
            new ContractOperation(new OperationKey(key), new OperationSpecification(NoRequest,
                new ResponseSpecifications([new ResponseSpecification(status,
                    new DeclaredContent(Json, new BodySpecification(body, DeclaredExamples.None())))]))),
            Resolution).Examples.Stream()];

    private static SchemaSpecification Order(string field, params string[] states) =>
        Schemas.Object("id", Schemas.WithExample("string", null, "\"ORD-1\""), field,
            Schemas.Enumerated("string", [.. states.Select(state => "\"" + state + "\"")]));

    private static List<string> Names(List<Example> examples) => [.. examples.Select(example => example.Name())];

    private static string Body(Example example) => example.Response().Payload?.Body?.Text() ?? string.Empty;
}
