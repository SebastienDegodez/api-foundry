using Foundry.Domain.Design;

namespace Foundry.UnitTest.Design;

/// <summary>
/// An undocumented operation whose path pattern is only proposed is left out of an update (E2.12, E2.13); a pattern a
/// person confirmed or corrected is an addition.
/// </summary>
public sealed class DecidedOperationTests
{
    private static readonly TrafficOperation Operation = new("GET", PathPattern.Parse("/orders/{orderId}", NamingOrigin.Person()));

    [Theory]
    [InlineData(PatternStatus.Proposed, true)]
    [InlineData(PatternStatus.Confirmed, false)]
    [InlineData(PatternStatus.Corrected, false)]
    public void Only_a_proposed_pattern_is_left_out(PatternStatus status, bool onlyProposed) =>
        Assert.Equal(onlyProposed, new DecidedOperation(Operation, status).PatternOnlyProposed);
}
