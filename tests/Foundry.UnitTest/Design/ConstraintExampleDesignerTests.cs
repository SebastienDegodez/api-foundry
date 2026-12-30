using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Design;

/// <summary>
/// The designer of a catalogue technique on request shapes and responses no scenario of story #12 declares: parameters,
/// nested properties, arrays, a missing validation error response, the 422 fallback. Each example is written <c>name |
/// parameters | body | status</c>. The technique of a gap is written with its text, <c>boundary-values</c>.
/// </summary>
public sealed class ConstraintExampleDesignerTests
{
    private static readonly ValueResolution Resolution = ValueResolution.Of(new Seed("4211"), ExamplesMode.Complete,
        ValueLanguage.French, new SeededDrawSource());
    private static readonly OperationKey List = new("GET /pastry");
    private static readonly OperationKey Order = new("POST /orders");
    private static readonly ExampleLabel Boundaries = ExampleLabel.Of(Technique.BoundaryValues);
    private static readonly SchemaSpecification Limit = Schemas.Bounded("integer", Schemas.Inclusive("1"), Schemas.Inclusive("2"));
    private static readonly SchemaSpecification Name = Schemas.WithExample("string", null, "\"Lea\"");

    private readonly ConstraintExampleDesigner designer = new(Boundaries, new BoundaryValuesV1());

    [Fact]
    public void SetsOneParameterAtATimeTheOthersNominal()
    {
        var parameters = new OrderedDictionary<string, SchemaSpecification>
        {
            ["name"] = Name,
            ["limit"] = Limit,
            ["tags"] = Schemas.Array(Name),
        };
        var request = new RequestSpecification(new ParameterSpecifications(parameters), null);

        var design = Run(designer, Contract(new ContractOperation(List, Specification(request, "200", "400"))), Resolution);

        Assert.Equal(
            [
                "boundary.values limit 1 | name=\"Lea\" limit=1 tags=[\"Lea\"] | - | 200",
                "boundary.values limit 0 | name=\"Lea\" limit=0 tags=[\"Lea\"] | - | 400",
                "boundary.values limit 2 | name=\"Lea\" limit=2 tags=[\"Lea\"] | - | 200",
                "boundary.values limit 3 | name=\"Lea\" limit=3 tags=[\"Lea\"] | - | 400",
            ],
            Lines(design));
        Assert.Equal(["GET /pastry name boundary-values no-constraint"], Gaps(design));
    }

    [Fact]
    public void TracesTheFieldItSetsToItsTechniqueInPlaceOfItsNominalValue()
    {
        var parameters = new OrderedDictionary<string, SchemaSpecification> { ["limit"] = Limit, ["name"] = Name };
        var request = new RequestSpecification(new ParameterSpecifications(parameters),
            Schemas.Object("quantity", Limit, "label", Name));

        var design = Run(designer, Contract(new ContractOperation(Order, Specification(request, "201", "400"))), Resolution);

        var traced = new OrderedDictionary<string, string[]>();
        foreach (var example in design.Examples.Stream())
        {
            traced[example.Name()] = [.. example.Values().Values
                .Where(trace => trace.Path.Text.StartsWith("request.", StringComparison.Ordinal))
                .Select(trace => trace.Path.Text + "=" + trace.Value().Json + " " + trace.Origin().Source)];
        }

        Assert.Equal(
            [
                "request.parameters.limit=1 technique boundary.values v1", "request.parameters.name=\"Lea\" contract",
                "request.body.quantity=1 generators.format v1", "request.body.label=\"Lea\" contract",
            ],
            traced["boundary.values limit 1"]);
        Assert.Equal(
            [
                "request.parameters.limit=1 generators.format v1", "request.parameters.name=\"Lea\" contract",
                "request.body.quantity=3 technique boundary.values v1", "request.body.label=\"Lea\" contract",
            ],
            traced["boundary.values quantity 3"]);
    }

    [Fact]
    public void ReportsAFieldNamedLikeAParameterOnceWhenNeitherIsCovered()
    {
        var parameters = new OrderedDictionary<string, SchemaSpecification> { ["name"] = Name };
        var request = new RequestSpecification(new ParameterSpecifications(parameters), Schemas.Object("name", Name));

        var design = Run(designer, Contract(new ContractOperation(Order, Specification(request, "201", "400"))), Resolution);

        Assert.Equal(["POST /orders name boundary-values no-constraint"], Gaps(design));
    }

    [Fact]
    public void ReportsALengthNoExampleHoldsAloneOrBesideTheValuesOfTheOther()
    {
        var request = new RequestSpecification(new ParameterSpecifications(new OrderedDictionary<string, SchemaSpecification>()),
            Schemas.Object("long", Schemas.Lengths(2_000_000_000, null), "code", Schemas.Lengths(1, 2_000_000_000)));

        var design = Run(designer, Contract(new ContractOperation(Order, Specification(request, "201", "400"))), Resolution);

        Assert.Equal(["boundary.values code length 1", "boundary.values code length 0"], design.Examples.Stream().Select(example => example.Name()));
        Assert.Equal(["POST /orders long boundary-values text-too-long", "POST /orders code boundary-values text-too-long"], Gaps(design));
    }

    [Fact]
    public void SetsANestedPropertyInsideTheNominalBody()
    {
        var body = Schemas.Object(
            "customer", Schemas.Object("age", Schemas.Bounded("integer", Schemas.Inclusive("18"), null), "name", Name),
            "lines", Schemas.Array(Name), "note", Schemas.Object());
        var request = new RequestSpecification(ParameterSpecifications.None(), body);

        var design = Run(designer, Contract(new ContractOperation(Order, Specification(request, "201", "400"))), Resolution);

        Assert.Equal(
            [
                "boundary.values customer.age 18 | - | {\"customer\":{\"age\":18,\"name\":\"Lea\"},\"lines\":[\"Lea\"],\"note\":{}} | 201",
                "boundary.values customer.age 17 | - | {\"customer\":{\"age\":17,\"name\":\"Lea\"},\"lines\":[\"Lea\"],\"note\":{}} | 400",
            ],
            Lines(design));
        Assert.Equal(["POST /orders customer.name boundary-values no-constraint"], Gaps(design));
    }

    [Fact]
    public void InventsNoErrorResponseAndReportsNothingForAFieldItsValidValuesCover()
    {
        var request = new RequestSpecification(ParameterSpecifications.None(), Schemas.Object("limit", Limit));

        var design = Run(designer, Contract(new ContractOperation(Order, Specification(request, "201", "404"))), Resolution);

        Assert.Equal(
            ["boundary.values limit 1 | - | {\"limit\":1} | 201", "boundary.values limit 2 | - | {\"limit\":2} | 201"],
            Lines(design));
        Assert.Empty(Gaps(design));
    }

    [Fact]
    public void ReportsTheFieldWithoutErrorResponseWhenNoneOfItsValuesGivesAnExample()
    {
        var request = new RequestSpecification(ParameterSpecifications.None(), Schemas.Object("limit", Limit));

        var design = Run(designer, Contract(new ContractOperation(Order, Specification(request, "404"))), Resolution);

        Assert.Empty(Lines(design));
        Assert.Equal(["POST /orders limit boundary-values no-error-response"], Gaps(design));
    }

    [Fact]
    public void ReportsNothingWhenEveryValueIsValidWithoutErrorResponse()
    {
        var partitions = new ConstraintExampleDesigner(ExampleLabel.Of(Technique.EquivalencePartitions), new EquivalencePartitionsV1());
        var request = new RequestSpecification(ParameterSpecifications.None(),
            Schemas.Object("gift", Schemas.Enumerated("boolean", "true", "false")));

        var design = Run(partitions, Contract(new ContractOperation(Order, Specification(request, "201"))), Resolution);

        Assert.Equal(["equivalence.partitions gift false | - | {\"gift\":false} | 201"], Lines(design));
        Assert.Empty(Gaps(design));
    }

    [Fact]
    public void ReportsNothingWhenEveryValueIsValidAndNoResponseGivesAnExample()
    {
        var partitions = new ConstraintExampleDesigner(ExampleLabel.Of(Technique.EquivalencePartitions), new EquivalencePartitionsV1());
        var request = new RequestSpecification(ParameterSpecifications.None(),
            Schemas.Object("gift", Schemas.Enumerated("boolean", "true", "false")));

        var design = Run(partitions, Contract(new ContractOperation(Order, Specification(request, "404"))), Resolution);

        Assert.Empty(Lines(design));
        Assert.Empty(Gaps(design));
    }

    [Fact]
    public void TakesTheDeclared422WhenNo400IsDeclared()
    {
        var request = new RequestSpecification(ParameterSpecifications.None(), Schemas.Object("limit", Limit));

        var design = Run(designer, Contract(new ContractOperation(Order, Specification(request, "422", "404", "201"))), Resolution);

        Assert.Equal(
            [
                "boundary.values limit 1 | - | {\"limit\":1} | 201", "boundary.values limit 0 | - | {\"limit\":0} | 422",
                "boundary.values limit 2 | - | {\"limit\":2} | 201", "boundary.values limit 3 | - | {\"limit\":3} | 422",
            ],
            Lines(design));
        Assert.Empty(Gaps(design));
    }

    [Fact]
    public void PrefersTheDeclared400ToThe422()
    {
        var request = new RequestSpecification(ParameterSpecifications.None(), Schemas.Object("limit", Limit));

        var design = Run(designer, Contract(new ContractOperation(Order, Specification(request, "422", "400"))), Resolution);

        Assert.Equal(
            ["boundary.values limit 0 | - | {\"limit\":0} | 400", "boundary.values limit 3 | - | {\"limit\":3} | 400"],
            Lines(design));
    }

    [Fact]
    public void LabelsEachExampleWithItsTechniqueAndAlgorithmInContractOrder()
    {
        var request = new RequestSpecification(ParameterSpecifications.None(), Schemas.Object("limit", Limit));
        var noField = new RequestSpecification(ParameterSpecifications.None(), Schemas.Scalar("string"));

        var design = Run(designer, Contract(new ContractOperation(List, Specification(noField, "200", "400")),
            new ContractOperation(Order, Specification(request, "200", "400"))), Resolution);

        Assert.Equal([Boundaries], design.Examples.Stream().Select(example => example.Label()).Distinct().ToList());
        Assert.Equal([Order], design.Examples.Stream().Select(example => example.Operation()).Distinct().ToList());
        Assert.Empty(Gaps(design));
    }

    private static ExampleDesign Run<T>(T technique, RestContract contract, ValueResolution resolution)
        where T : IExampleTechnique =>
        technique.Design(contract, resolution);

    private static OperationSpecification Specification(RequestSpecification request, params string[] statuses) =>
        new(request, new ResponseSpecifications([.. statuses.Select(status => ContentResponse.Of(status, null))]));

    private static RestContract Contract(params ContractOperation[] operations) =>
        new(ApiIdentity.Of("Shop API", "1.0"), new ContractPaths(new ContractOperations(operations)));

    private static List<string> Lines(ExampleDesign design) =>
        [.. design.Examples.Stream().Select(example =>
            example.Name() + " | " + Parameters(example) + " | "
            + (example.Request().Body?.Json ?? "-") + " | " + example.Response().Status)];

    private static string Parameters(Example example)
    {
        if (example.Request().Parameters.IsEmpty())
        {
            return "-";
        }

        var parameters = new System.Text.StringBuilder();
        example.Request().Parameters.ForEach((name, value) => parameters.Append(' ').Append(name).Append('=').Append(value.Json));
        return parameters.ToString().Trim();
    }

    private static List<string> Gaps(ExampleDesign design) =>
        [.. design.Gaps().Select(gap =>
            gap.Operation().Value + " " + gap.Field() + " " + gap.Label().Technique.Text + " " + gap.Reason().Text())];
}
