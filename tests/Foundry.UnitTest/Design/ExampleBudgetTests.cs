using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Design;

/// <summary>
/// The bound of one generation, for calls as for messages: each technique stops at 5,000 examples or at its equal share of 2 million characters, and
/// says on which operations it left examples out.
/// </summary>
public sealed class ExampleBudgetTests
{
    private static readonly SchemaSpecification Bounded = Schemas.Bounded("integer", Schemas.Inclusive("1"), Schemas.Inclusive("9"));

    [Fact]
    public void A_technique_stops_at_its_bound_of_examples_and_reports_each_operation_it_leaves_out()
    {
        var design = Design([new ConstraintExampleDesigner(ExampleLabel.Of(Technique.BoundaryValues), new BoundaryValuesV1())], 2_502, _ => Schemas.Object("a", Bounded));

        Assert.Equal(5_000, design.Examples.Stream().Count());
        Assert.Equal("POST /2499", design.Examples.Stream().Last().Operation().Value);
        Assert.Equal(["POST /2500  boundary-values too-many-examples", "POST /2501  boundary-values too-many-examples"], Gaps(design));
    }

    [Fact]
    public void A_technique_stopped_in_an_operation_keeps_what_it_designed_there()
    {
        var design = Design([new ConstraintExampleDesigner(ExampleLabel.Of(Technique.BoundaryValues), new BoundaryValuesV1())], 1_668, _ => Schemas.Object("a", Bounded, "b", Schemas.Enumerated("string", "\"x\""), "c", Schemas.Bounded("integer", Schemas.Inclusive("1"), null)));

        Assert.Equal(5_000, design.Examples.Stream().Count());
        Assert.Equal(["POST /1666", "POST /1666"], design.Examples.Stream().TakeLast(2).Select(example => example.Operation().Value));
        Assert.Equal(["POST /1666  boundary-values too-many-examples", "POST /1667  boundary-values too-many-examples"],
            Gaps(design).Where(gap => gap.EndsWith("too-many-examples", StringComparison.Ordinal)));
    }

    [Fact]
    public void Exactly_the_bound_leaves_nothing_out() =>
        Assert.Empty(Gaps(Design([new ConstraintExampleDesigner(ExampleLabel.Of(Technique.BoundaryValues), new BoundaryValuesV1())], 2_500, _ => Schemas.Object("a", Bounded))));

    [Fact]
    public void Each_technique_has_its_own_bound_so_that_no_nominal_example_is_lost()
    {
        var design = Design([new NominalExampleDesigner(), new ConstraintExampleDesigner(ExampleLabel.Of(Technique.BoundaryValues), new BoundaryValuesV1())], 2_501, _ => Schemas.Object("a", Bounded));

        Assert.Equal(2_501, design.Examples.Stream().Count(example => example.Technique() == Technique.Nominal));
        Assert.Equal(["POST /2500  boundary-values too-many-examples"], Gaps(design));
    }

    [Fact]
    public void A_technique_stops_at_its_bound_of_characters()
    {
        var text = "\"" + new string('a', 600_000) + "\"";

        var design = Design([new NominalExampleDesigner()], 6, _ => Schemas.Object("a", Schemas.WithExample("string", null, text)));

        Assert.Equal(4, design.Examples.Stream().Count());
        Assert.Equal(["POST /4  nominal too-many-examples", "POST /5  nominal too-many-examples"], Gaps(design));
    }

    [Fact]
    public void The_techniques_of_a_generation_share_its_characters_equally()
    {
        var text = "\"" + new string('a', 600_000) + "\"";

        var design = Design([new NominalExampleDesigner(), new ConstraintExampleDesigner(ExampleLabel.Of(Technique.BoundaryValues), new BoundaryValuesV1())], 4,
            _ => Schemas.Object("a", Schemas.WithExample("string", null, text), "b", Bounded));

        Assert.Equal(["nominal", "boundary-values", "boundary-values", "nominal"], design.Examples.Stream().Select(example => example.Technique().Text));
        Assert.Equal(["POST /1 boundary-values", "POST /2 nominal", "POST /2 boundary-values", "POST /3 nominal", "POST /3 boundary-values"],
            design.Gaps().Where(gap => gap.Reason() == GapReason.TooManyExamples).Select(gap => gap.Operation().Value + " " + gap.Label().Technique.Text));
    }

    [Fact]
    public void What_a_technique_reports_counts_too()
    {
        var fields = Enumerable.Range(0, 2_000).SelectMany(field => new object[] { "f" + field, Schemas.WithExample("string", null, "\"x\"") }).ToArray();

        var gaps = Gaps(Design([new ConstraintExampleDesigner(ExampleLabel.Of(Technique.BoundaryValues), new BoundaryValuesV1())], 102, _ => Schemas.Object(fields)));

        Assert.Equal(200_002, gaps.Count);
        Assert.Equal(["POST /100  boundary-values too-many-examples", "POST /101  boundary-values too-many-examples"], gaps.TakeLast(2));
    }

    [Fact]
    public void The_characters_of_an_example_are_those_of_its_parameters_its_headers_and_its_bodies()
    {
        var parameters = new ExampleParameters(
            new Dictionary<string, ExampleValue> { ["ab"] = new("\"c\""), ["d"] = new("1") },
            new Dictionary<string, string> { ["h"] = "xyz" });

        Assert.Equal(6 + 1 + 1 + 3 + 2 + 1, new ExampleExchange(new ExampleRequest(parameters, new ExampleValue("[]")), new ExampleResponse("200", new Payload(new MediaType("application/json"), new ExampleValue("7")))).Characters());
        Assert.Equal(0, new ExampleExchange(new ExampleRequest(new ExampleParameters(new Dictionary<string, ExampleValue>()), null), new ExampleResponse("204", null)).Characters());
    }

    [Fact]
    public void Each_technique_cites_itself_in_what_it_leaves_out() =>
        Assert.Equal(["nominal", "declared-error", "state-transitions"],
            new IExampleTechnique[] { new NominalExampleDesigner(), new DeclaredErrorDesigner(), new StateExampleDesigner() }.Select(technique => technique.Label.Technique.Text));

    private static ExampleDesign Design(IReadOnlyList<IExampleTechnique> techniques, int operations, Func<int, SchemaSpecification> body) =>
        new ExampleDesigner(techniques).Design(
            new RestContract(ApiIdentity.Of("a", "1"), new ContractPaths(new ContractOperations([.. Enumerable.Range(0, operations).Select(operation => new ContractOperation(
                new OperationKey("POST /" + operation),
                new OperationSpecification(
                    new RequestSpecification(new ParameterSpecifications(new OrderedDictionary<string, SchemaSpecification>()), body(operation)),
                    new ResponseSpecifications([new ResponseSpecification("204", null, [])]))))]))),
            ValueResolution.Of(new Seed("4211"), ExamplesMode.Complete, ValueLanguage.French, new SeededDrawSource()));

    private static List<string> Gaps(ExampleDesign design) =>
        [.. design.Gaps().Select(gap => gap.Operation().Value + " " + gap.Field() + " " + gap.Label().Technique.Text + " " + gap.Reason().Text())];
}
