namespace Foundry.UnitTest.Proposal;

using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

/// <summary>Port of ProvenanceTest.java.</summary>
public sealed class ProvenanceTests
{
    [Fact]
    public void AnItemWhoseValuesAreNotTracedHasNoValueAndNoNote()
    {
        Provenance provenance = new("boundary-values", new AlgorithmReference("boundary.values", 1));
        Assert.Empty(provenance.Values());
        Assert.Empty(provenance.Notes());
        Assert.Equal(ItemValues.None(), new Provenance("nominal").Traced());
    }
}
