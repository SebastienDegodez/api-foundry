using Foundry.Domain.Design;

namespace Foundry.UnitTest.Design;

/// <summary>The eight algorithms of PRD §8 and which of them a team can switch off (E1.12). Port of BuiltInAlgorithmsTest.java.</summary>
public sealed class BuiltInAlgorithmsTests
{
    [Fact]
    public void ListsTheEightAlgorithmsInTheOrderOfTheContextScreen() =>
        Assert.Equal(
            [
                "equivalence.partitions v1", "boundary.values v1", "state.transitions v1", "generators.format v1",
                "path.naming v2", "schema.inference v1", "diff.classifier v1", "traffic.dedup v1",
            ],
            BuiltInAlgorithms.References().Select(reference => reference.Text()));

    [Fact]
    public void ATeamCanSwitchOffOnlyTheAlgorithmsOfTheTechniquesAPersonSelects() =>
        Assert.Equal(
            ["boundary.values v1", "equivalence.partitions v1", "state.transitions v1"],
            Technique.SwitchableAlgorithms().Select(reference => reference.Text()).Order(StringComparer.Ordinal));
}
