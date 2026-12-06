using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Design;

/// <summary>
/// The links of story #18 (E1.3, PRD §14): the stable scenario reference, the step patterns, and the order tag &gt;
/// reference &gt; pattern with orphans and uncovered scenarios. Port of ScenarioLinkerTest.java.
/// </summary>
public sealed class ScenarioLinkerTests
{
    private const string Feature = "features/order-flow.feature";

    private static readonly OperationKey Order = new("POST /orders");
    private static readonly OperationKey Read = new("GET /pastry/{name}");

    [Fact]
    public void AReferenceNamesAFeatureAndAScenario()
    {
        Assert.Throws<ArgumentException>(() => ScenarioReference.Parse("features/order.feature"));
        Assert.Throws<ArgumentException>(() => new ScenarioReference(" ", "name"));
        Assert.Throws<ArgumentException>(() => new ScenarioReference(Feature, ""));
        Assert.Throws<ArgumentException>(() => new ScenarioReference(null!, "name"));
        Assert.Throws<ArgumentException>(() => new ScenarioReference(Feature, null!));
    }

    [Fact]
    public void TheOperationTagNamesTheVerbAndThePath()
    {
        var tagged = Scenario.Of(Feature, "Consulter", ["@smoke", "@operation:GET_/pastry/{name}"], [], ScenarioRows.None());

        Assert.Equal(Read, tagged.TaggedOperation());
        Assert.Null(ScenarioOf("Sans tag", "Claire attend").TaggedOperation());
    }

    [Theory]
    [InlineData("Claire commande {int} éclairs", "Claire commande 3 éclairs", true)]
    [InlineData("Claire commande {int} éclairs", "Claire commande trois éclairs", false)]
    [InlineData("Claire paie {float} euros", "Claire paie 4.40 euros", true)]
    [InlineData("Claire paie {float} euros", "Claire paie x euros", false)]
    [InlineData("Claire choisit {word}", "Claire choisit Eclair", true)]
    [InlineData("Claire choisit {word}", "Claire choisit un éclair", false)]
    [InlineData("Claire écrit {string}", "Claire écrit \"merci\"", true)]
    [InlineData("Claire écrit {string}", "Claire écrit merci", false)]
    [InlineData("Claire dit {}", "Claire dit bonjour à tous", true)]
    [InlineData("Claire (paie) [vite]", "Claire (paie) [vite]", true)]
    public void TheAnonymousTypesCaptureWithoutNamingAField(string expression, string step, bool matches)
    {
        var captured = new StepPattern(expression).Match(step);

        Assert.Equal(matches ? 0 : -1, captured?.Count ?? -1);
    }

    [Fact]
    public void AStepPatternHasAnExpression()
    {
        Assert.Throws<ArgumentException>(() => new StepPattern(" "));
        Assert.Throws<ArgumentException>(() => new StepPattern(null!));
    }

    [Fact]
    public void AScenarioLinkedToAnOperationTheContractLacksIsUncovered()
    {
        var tagged = Scenario.Of(Feature, "Annuler", ["@operation:DELETE_/orders/{id}"], [], ScenarioRows.None());
        var alone = ScenarioOf("Suivre une livraison", "Claire suit sa livraison");

        var coverage = ScenarioLinker.Link([tagged, alone], new ScenarioMappings([], []), [Order]);

        Assert.Equal(new ScenarioCoverage([], [], [tagged.Reference(), alone.Reference()]), coverage);
    }

    [Fact]
    public void TheStepsOfTheBackgroundLinkNoScenarioItsOwnStepsDo()
    {
        var pay = new OperationKey("POST /orders/{orderId}/payments");
        var paying = Scenario.Of(
            Feature,
            "Payer une commande",
            [],
            new ScenarioSteps(["Claire crée une commande"], ["Claire paie la commande"]),
            ScenarioRows.None());
        var waiting = Scenario.Of(
            Feature,
            "Attendre",
            [],
            new ScenarioSteps(["Claire crée une commande"], ["Claire attend"]),
            ScenarioRows.None());
        var mappings = new ScenarioMappings(
            [],
            [new ScenarioMappings.PatternMapping(new StepPattern("Claire crée une commande"), Order),
                new ScenarioMappings.PatternMapping(new StepPattern("Claire paie la commande"), pay)]);

        var coverage = ScenarioLinker.Link([paying, waiting], mappings, [Order, pay]);

        Assert.Equal([pay], coverage.Links.Select(link => link.Operation()));
        Assert.Equal([waiting.Reference()], coverage.UncoveredScenarios());
        Assert.Equal(["Claire crée une commande", "Claire paie la commande"], paying.Run());
    }

    [Fact]
    public void AReferenceIntoAGivenFeatureThatNamesNoScenarioIsAnOrphanOnce()
    {
        var renamed = ScenarioReference.Of(Feature, "Annuler une commande");
        var otherFile = ScenarioReference.Of("features/pastry.feature", "Commander un millefeuille");
        var existing = ScenarioOf("Annuler la commande", "Claire annule");
        var mappings = new ScenarioMappings(
            [new ScenarioMappings.ReferenceMapping(renamed, Order),
                new ScenarioMappings.ReferenceMapping(renamed, Read),
                new ScenarioMappings.ReferenceMapping(otherFile, Read),
                new ScenarioMappings.ReferenceMapping(existing.Reference(), Order)],
            []);

        var coverage = ScenarioLinker.Link([existing], mappings, [Order]);

        Assert.Equal([renamed], coverage.OrphanReferences());
        Assert.Empty(coverage.UncoveredScenarios());
    }

    private static Scenario ScenarioOf(string name, string step) =>
        Scenario.Of(Feature, name, [], [step], ScenarioRows.None());
}
