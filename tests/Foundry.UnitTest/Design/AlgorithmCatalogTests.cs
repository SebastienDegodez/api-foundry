using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Design;

/// <summary>
/// The catalogue's branches no scenario reaches: a technique whose algorithm is not declared, the nominal technique, the
/// declaration order.
/// </summary>
public sealed class AlgorithmCatalogTests
{
    private static readonly DeclaredAlgorithm Boundaries = new(new BoundaryValuesV1(), new AlgorithmSource("built-in boundaries"));
    private static readonly DeclaredAlgorithm Partitions = new(new EquivalencePartitionsV1(), new AlgorithmSource("built-in partitions"));

    [Fact]
    public void RefusesTheGherkinTechniqueWhichTheScenariosRun()
    {
        Assert.Equal(
            "gherkin",
            Assert.Throws<TechniqueNotSupportedException>(() => AlgorithmCatalog.Of([]).TechniqueFor(Technique.Gherkin)).Technique);
    }
}
