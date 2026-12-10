using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.SharedKernel;

/// <summary>
/// An owner Foundry cannot tell (API ownership rule, fail closed): it is neither common nor any team's, admits no team,
/// refuses every change with its own refusal, while a known owner keeps its rules.
/// </summary>
public sealed class ApiOwnerTests
{
    private static readonly TeamSpaceId Payments = new("payments-team");
    private static readonly TeamSpaceId Orders = new("orders-team");
    private static readonly ApiIdentity OrderApi = ApiIdentity.Of("Order API", "1.3");
    private static readonly RepositoryName OrderRepository = new(Forge.GitHub, "payments/order-api");

    [Fact]
    public void AKnownOwnerIsNeverUnknownAndKeepsItsRules()
    {
        var owned = ApiOwner.Of([Payments]);

        Assert.False(owned.IsUnknown());
        Assert.False(owned.IsCommon());
        Assert.True(owned.Admits(Payments));
        Assert.True(ApiOwner.Common().IsCommon());
        Assert.False(ApiOwner.Common().IsUnknown());
        Assert.True(ApiOwner.Common().Admits(Payments));
        Assert.False(owned.Admits(Orders));
        Assert.Equal(ApiOwner.Common(), ApiOwner.Of([]));
        Assert.NotEqual(ApiOwner.Common(), ApiOwner.Unknown());
        owned.RequireChangeBy(Payments, OrderApi);
        Assert.Throws<ApiOwnedByAnotherTeamException>(() => owned.RequireChangeBy(Orders, OrderApi));
    }

    [Fact]
    public void AnOwnerAlwaysSaysWhetherItIsKnownAndAnUnknownOneNamesNoTeam()
    {
        var refusal = Assert.Throws<ArgumentException>(() => new ApiOwner([Payments], OwnerKnowledge.Unknown));

        Assert.StartsWith(ApiOwner.UnknownOwnerNamesNoTeam, refusal.Message, StringComparison.Ordinal);
        Assert.Equal([Payments], new ApiOwner([Payments], OwnerKnowledge.Known).Teams);
    }
}
