using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.SharedKernel;

/// <summary>
/// An owner Foundry cannot tell (API ownership rule, fail closed): it is neither common nor any team's, admits no team,
/// refuses every change with its own refusal, while a known owner keeps its rules. Port of ApiOwnerTest.java.
/// </summary>
public sealed class ApiOwnerTests
{
    private static readonly TeamSpaceId Payments = new("payments-team");
    private static readonly TeamSpaceId Orders = new("orders-team");
    private static readonly ApiIdentity OrderApi = ApiIdentity.Of("Order API", "1.3");
    private static readonly RepositoryName OrderRepository = new(Forge.GitHub, "payments/order-api");

    [Fact]
    public void AnUnknownOwnerIsNeitherCommonNorAnyTeamsAndAdmitsNoTeam()
    {
        var unknown = ApiOwner.Unknown();

        Assert.False(unknown.IsCommon());
        Assert.True(unknown.IsUnknown());
        Assert.False(unknown.Admits(Payments));
        Assert.Empty(unknown.Teams);
        Assert.Equal(OwnerKnowledge.Unknown, unknown.Knowledge);
    }

    [Fact]
    public void AnUnknownOwnerRefusesEveryChangeOfTheApiWithItsOwnRefusal()
    {
        var refusal = Assert.Throws<ApiOwnerUnknownException>(() => ApiOwner.Unknown().RequireChangeBy(Payments, OrderApi));

        Assert.Same(OrderApi, refusal.Api);
        Assert.Equal("ApiOwnerUnknown", refusal.Message);
        Assert.Throws<RepositoryOwnedByAnotherTeamException>(() => ApiOwner.Unknown().RequireChangeBy(Payments, OrderRepository));
    }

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

    [Fact]
    public void ATeamListIsSortedAndWithoutDuplicates() =>
        Assert.Equal([Orders, Payments], ApiOwner.Of([Payments, Orders, Payments]).Teams);

    [Fact]
    public void OnlyTheSoleOwnerIsSolely()
    {
        Assert.True(ApiOwner.Of([Payments]).IsSolely(Payments));
        Assert.False(ApiOwner.Of([Payments, Orders]).IsSolely(Payments));
    }
}
