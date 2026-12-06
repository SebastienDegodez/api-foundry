using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Design;

/// <summary>
/// The catalogue's branches no scenario reaches: a technique whose algorithm is not declared, the nominal technique, the
/// declaration order. Port of AlgorithmCatalogTest.java.
/// </summary>
public sealed class AlgorithmCatalogTests
{
    private static readonly DeclaredAlgorithm Boundaries = new(new BoundaryValuesV1(), new AlgorithmSource("built-in boundaries"));
    private static readonly DeclaredAlgorithm Partitions = new(new EquivalencePartitionsV1(), new AlgorithmSource("built-in partitions"));

    [Fact]
    public void KeepsTheDeclarationOrder()
    {
        Assert.Equal(
            [new AlgorithmReference("equivalence.partitions", 1), new AlgorithmReference("boundary.values", 1)],
            AlgorithmCatalog.Of([Partitions, Boundaries]).Algorithms());
    }

    [Fact]
    public void RefusesASecondAlgorithmOfTheSameReferenceNamingBothSources()
    {
        var plugin = new DeclaredAlgorithm(new EquivalencePartitionsV1(), new AlgorithmSource("plugin"));

        var refusal = Assert.Throws<DuplicateAlgorithmException>(() => AlgorithmCatalog.Of([Boundaries, Partitions, plugin]));

        Assert.Equal(
            ["equivalence.partitions v1", "built-in partitions", "plugin"],
            [refusal.Algorithm.Text(), refusal.FirstSource().Name, refusal.SecondSource().Name]);
    }

    [Fact]
    public void RefusesTheGherkinTechniqueWhichTheScenariosRun()
    {
        Assert.Equal(
            "gherkin",
            Assert.Throws<TechniqueNotSupportedException>(() => AlgorithmCatalog.Of([]).TechniqueFor(Technique.Gherkin)).Technique);
    }

    [Fact]
    public void RefusesATechniqueWhoseAlgorithmIsNotDeclared()
    {
        var catalog = AlgorithmCatalog.Of([Boundaries]);

        var refusal = Assert.Throws<AlgorithmNotFoundException>(() => catalog.TechniqueFor(Technique.EquivalencePartitions));

        Assert.Equal(new AlgorithmReference("equivalence.partitions", 1), refusal.Algorithm);
    }
}
