using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Design;

/// <summary>
/// The valid value of a partition (#1050): the mock serves one example per request, so that a value the nominal example already sends
/// needs no example of its own. Each example is written <c>name | body | status</c>.
/// </summary>
public sealed class PartitionRepresentativeTests
{
    private const string Lea = "{\"email\":\"lea@example.com\"}";
    private static readonly ConstraintExampleDesigner Partitions = new(ExampleLabel.Of(Technique.EquivalencePartitions), new EquivalencePartitionsV1());
    private static readonly ConstraintExampleDesigner Boundaries = new(ExampleLabel.Of(Technique.BoundaryValues), new BoundaryValuesV1());
    private static readonly SchemaSpecification Email = Schemas.Object("email", Schemas.WithExample("string", "email", "\"lea@example.com\""));

    [Fact]
    public void TheNominalExampleStandsForThePartitionItsValueBelongsTo() =>
        Assert.Equal(
            ["nominal | " + Lea + " | 201", "equivalence.partitions email not-an-email | {\"email\":\"not-an-email\"} | 400"],
            Lines(Design(Email, ["201", "400"], new NominalExampleDesigner(), Partitions)));

    [Fact]
    public void ThePartitionKeepsItsRepresentativeWhenNoOtherExampleSendsIt() =>
        Assert.Equal(
            ["equivalence.partitions email lea@example.com | " + Lea + " | 201", "equivalence.partitions email not-an-email | {\"email\":\"not-an-email\"} | 400"],
            Lines(Design(Email, ["201", "400"], Partitions)));

    [Fact]
    public void AFieldWithoutAnyExampleOfItsOwnIsReportedNotCovered()
    {
        var design = Design(Email, ["201"], new NominalExampleDesigner(), Partitions);

        Assert.Equal(["nominal | " + Lea + " | 201"], Lines(design));
        Assert.Equal(GapReason.NoErrorResponse, Assert.Single(design.Gaps()).Reason());
    }

    [Fact]
    public void ABoundaryIsAValueOfItsOwnEvenWhenTheNominalExampleSendsIt()
    {
        var size = Schemas.Object("size", Schemas.Bounded("integer", Schemas.Inclusive("1"), Schemas.Inclusive("1")));

        Assert.Equal(
            ["nominal | {\"size\":1} | 201", "boundary.values size 1 | {\"size\":1} | 201"],
            Lines(Design(size, ["201"], new NominalExampleDesigner(), Boundaries)));
    }

    private static ExampleDesign Design(SchemaSpecification body, string[] statuses, params IExampleTechnique[] techniques)
    {
        var specification = new OperationSpecification(
            new RequestSpecification(ParameterSpecifications.None(), body),
            new ResponseSpecifications([.. statuses.Select(status => ContentResponse.Of(status, null))]));
        var contract = new RestContract(ApiIdentity.Of("Shop API", "1.0"),
            new ContractPaths(new ContractOperations([new ContractOperation(new OperationKey("POST /customers"), specification)])));
        return new ExampleDesigner(techniques).Design(contract,
            ValueResolution.Of(new Seed("4211"), ExamplesMode.Complete, ValueLanguage.French, new SeededDrawSource()));
    }

    private static List<string> Lines(ExampleDesign design) =>
        [.. design.Examples.Stream().Select(example => example.Name() + " | " + example.Request().Body?.Json + " | " + example.Response().Status)];
}
