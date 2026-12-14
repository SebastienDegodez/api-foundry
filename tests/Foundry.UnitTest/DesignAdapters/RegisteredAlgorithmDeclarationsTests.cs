using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Plugin;

namespace Foundry.UnitTest.DesignAdapters;

/// <summary>The algorithms Foundry declares: its core's two first, then the host's own, each with its type as source.</summary>
public sealed class RegisteredAlgorithmDeclarationsTests
{


    [Fact]
    public async Task The_async_declarations_are_the_sync_declarations()
    {
        var registered = new RegisteredAlgorithmDeclarations([new SecondPlugin(), new FirstPlugin()]);

        var declared = await registered.DeclaredAsync(TestContext.Current.CancellationToken);

        Assert.Equal(registered.Declared().Count, declared.Count);
    }

    [Fact]
    public void TheCoreAlgorithmsAreDeclaredInOrderWithTheirTypeAsSource()
    {
        var declared = new RegisteredAlgorithmDeclarations().Declared();

        Assert.Equal(
            ["Foundry.Domain.Design.BoundaryValuesV1", "Foundry.Domain.Design.EquivalencePartitionsV1"],
            declared.Select(algorithm => algorithm.Source.Name));
        Assert.Equal(
            [new AlgorithmReference("boundary.values", 1), new AlgorithmReference("equivalence.partitions", 1)],
            declared.Select(algorithm => algorithm.Reference));
    }

    [Fact]
    public void ThePluginsOfTheHostFollowTheCoreInTheOrderTheyAreRegistered()
    {
        var declared = new RegisteredAlgorithmDeclarations([new SecondPlugin(), new FirstPlugin()]).Declared();

        Assert.Equal(
            [typeof(BoundaryValuesV1).FullName, typeof(EquivalencePartitionsV1).FullName, typeof(SecondPlugin).FullName, typeof(FirstPlugin).FullName],
            declared.Select(algorithm => algorithm.Source.Name));
    }

    private sealed class FirstPlugin : IDesignAlgorithm
    {
        public AlgorithmReference Reference => new("company.first", 1);

        public IReadOnlyList<DesignedValue> Values(SchemaSpecification field) => [];
    }

    private sealed class SecondPlugin : IDesignAlgorithm
    {
        public AlgorithmReference Reference => new("company.second", 1);

        public IReadOnlyList<DesignedValue> Values(SchemaSpecification field) => [];
    }
}
