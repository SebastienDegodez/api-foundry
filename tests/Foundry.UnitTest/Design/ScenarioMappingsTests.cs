using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Design;

/// <summary>The domain's rule on the team's written mappings (E1.3): a reference naming no scenario is left out.</summary>
public sealed class ScenarioMappingsTests
{
    private static readonly OperationKey Order = new("POST /orders");

    [Fact]
    public void AReferenceNamingNoScenarioIsLeftOutAndThePatternsAreKept()
    {
        var mappings = ScenarioMappings.Of(
            [("commander-un-eclair", Order), ("features/pastry.feature#commander", Order)],
            [("je commande un {produit}", Order)]);

        Assert.Equal(
            [new ScenarioReference("features/pastry.feature", "commander")],
            mappings.References.Select(mapping => mapping.Reference).ToList());
        Assert.Equal([Order], mappings.References.Select(mapping => mapping.Operation).ToList());
        Assert.Single(mappings.Patterns);
    }

    [Fact]
    public void NoWrittenMappingGivesNoLink() =>
        Assert.Empty(ScenarioMappings.Of([], []).References);
}
