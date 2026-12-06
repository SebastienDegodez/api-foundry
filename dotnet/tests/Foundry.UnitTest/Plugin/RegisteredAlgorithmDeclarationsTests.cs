using Foundry.Domain.Design;
using Foundry.Infrastructure.Plugin;

namespace Foundry.UnitTest.Plugin;

/// <summary>The algorithms Foundry declares: the core's two, in discovery order, then the ones the host registers.</summary>
public sealed class RegisteredAlgorithmDeclarationsTests
{
    [Fact]
    public void TheCoreDeclaresItsTwoAlgorithmsInDiscoveryOrder()
    {
        var declared = new RegisteredAlgorithmDeclarations().Declared();

        Assert.Equal(["Foundry.Domain.Design.BoundaryValuesV1", "Foundry.Domain.Design.EquivalencePartitionsV1"], declared.Select(algorithm => algorithm.Source.Name));
    }

    [Fact]
    public void ThePluginsTheHostRegistersComeAfterTheCore()
    {
        var declared = new RegisteredAlgorithmDeclarations([new BoundaryValuesV1()]).Declared();

        Assert.Equal(3, declared.Count);
        Assert.Equal("Foundry.Domain.Design.BoundaryValuesV1", declared[2].Source.Name);
    }
}
