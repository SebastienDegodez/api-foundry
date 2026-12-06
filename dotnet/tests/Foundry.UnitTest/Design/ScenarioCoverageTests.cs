using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Design;

/// <summary>
/// What one attached feature file gives at step 2 of Generate (E1.3, PRD §19 Générer zone 5): its scenarios, the linked
/// then the uncovered, and the operations they link to, each once. Port of ScenarioCoverageTest.java.
/// </summary>
public sealed class ScenarioCoverageTests
{
    private const string Feature = "features/claims.feature";

    private static readonly OperationKey Read = new("GET /claims/{claimId}");
    private static readonly OperationKey Close = new("POST /claims/{claimId}/close");

    [Fact]
    public void TheScenariosAreTheLinkedThenTheUncoveredAndSameNamedOnesCountTwice()
    {
        var coverage = ScenarioLinker.Link(
            [Tagged("Consulter", Read), Tagged("Consulter", Read), Tagged("Clore", Close),
                Scenario.Of(Feature, "Suivre", [], ["Lina suit"], ScenarioRows.None())],
            new ScenarioMappings([], []),
            [Read, Close]);

        Assert.Equal(
            [Feature + "#consulter", Feature + "#consulter", Feature + "#clore", Feature + "#suivre"],
            coverage.Scenarios().Select(reference => reference.Text()));
        Assert.Equal([Read, Close], coverage.LinkedOperations());
    }

    private static Scenario Tagged(string name, OperationKey operation) =>
        Scenario.Of(Feature, name, ["@operation:" + operation.Value.Replace(' ', '_')], [], ScenarioRows.None());
}
