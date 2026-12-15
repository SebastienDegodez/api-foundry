using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Proposal;

/// <summary>
/// What the merge into the API's APIMetadata file decides (#626 AC-07): a dispatcher is keyed by its operation alone, so a
/// proposed operation the file already fixes is never added, whatever its rule; the others are added in proposal order.
/// </summary>
public sealed class DispatchersMergeTests
{
    private static readonly OperationKey Holders = new("GET /holders/{holderId}");
    private static readonly OperationKey Quotes = new("POST /contracts/quotes");
    private static readonly OperationKey Contracts = new("GET /contracts");

    [Fact]
    public void An_operation_the_file_fixes_is_not_added_and_the_others_are_in_proposal_order()
    {
        var merge = DispatchersMerge.Of([Holders], [Quotes, Holders, Contracts]);

        Assert.Equal([Quotes, Contracts], merge.Added);
        Assert.False(merge.AddsNothing());
    }

    [Fact]
    public void Nothing_is_new_when_the_file_fixes_every_proposed_operation()
    {
        var merge = DispatchersMerge.Of([Contracts, Holders], [Holders, Contracts]);

        Assert.Empty(merge.Added);
        Assert.True(merge.AddsNothing());
    }
}
