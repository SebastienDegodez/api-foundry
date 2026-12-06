namespace Foundry.UnitTest.Proposal;

using Foundry.Domain.Proposal;

/// <summary>A review item stands for at least one observed call (E2.16).</summary>
public sealed class RepresentedCallsTests
{
    [Fact]
    public void AnItemStandsForAtLeastOneCall()
    {
        Assert.Equal(1, new RepresentedCalls(1).Count);
        Assert.Throws<ArgumentException>(() => new RepresentedCalls(0));
    }
}
