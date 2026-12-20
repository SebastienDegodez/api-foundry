using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Catalogue;

/// <summary>The divergences of an API, operation by operation (EP-001-S24): read by the key of an operation, equal when they hold the same counts.</summary>
public sealed class OperationDivergencesTest
{
    private static readonly OperationDivergence Refunds = new(new OperationKey("POST /refunds"), new DivergenceCounts(1, 0, 0));
    private static readonly OperationDivergence Capture = new(new OperationKey("POST /payments/{paymentId}/capture"), new DivergenceCounts(0, 2, 1));

    [Fact]
    public void The_divergences_of_an_operation_are_read_by_its_key_and_none_for_an_operation_without_any()
    {
        var divergences = OperationDivergences.Of([Refunds, Capture]);

        Assert.Equal(new DivergenceCounts(0, 2, 1), divergences.Of(new OperationKey("POST /payments/{paymentId}/capture")));
        Assert.Null(divergences.Of(new OperationKey("GET /refunds/{id}")));
        Assert.Equal([Refunds, Capture], divergences);
    }

    [Fact]
    public void Two_are_equal_when_they_hold_the_same_counts_in_the_same_order()
    {
        Assert.Equal(OperationDivergences.Of([Refunds, Capture]), OperationDivergences.Of([Refunds, Capture]));
        Assert.Equal(OperationDivergences.Of([Refunds]).GetHashCode(), OperationDivergences.Of([Capture]).GetHashCode());
        Assert.NotEqual(OperationDivergences.Of([Refunds, Capture]), OperationDivergences.Of([Capture, Refunds]));
        Assert.NotEqual(OperationDivergences.Of([Refunds]), OperationDivergences.Of([Refunds, Capture]));
        Assert.False(OperationDivergences.None.Equals(null));
        Assert.False(OperationDivergences.None.Equals((object)"none"));
        Assert.True(OperationDivergences.None.Equals((object)OperationDivergences.Of([])));
    }
}
