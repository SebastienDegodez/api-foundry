using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using OrderContracts = Foundry.UnitTest.FieldDivergences.OrderContracts;

namespace Foundry.UnitTest.Design;

/// <summary>
/// The field divergences built from plain values (E2.9, E2.10, E2.11): the owner that admits the team, the first contract
/// read per API, the calls that reach an API and the comparison that leaves an API out. No port, no Gherkin.
/// </summary>
public sealed class FieldDivergencesTests
{
    private static readonly MediaType Json = new("application/json");
    private static readonly TeamSpaceId Shop = new("shop-team");
    private static readonly TeamSpaceId Payments = new("payments-team");
    private const string Divergent = "{\"customer\":{\"id\":\"C-1\"}}";
    private const string Conforming = "{\"customer\":{\"id\":\"C-1\",\"email\":\"lea@example.com\"}}";
    private const string Answer = "{\"id\":\"O-1\",\"status\":\"PAID\"}";

    [Fact]
    public void ListsTheOperationWhoseCallDivergesFromItsContract()
    {
        var found = Apis(
            [Read(OrderContracts.OrderApi(), ApiOwner.Of([Shop]))],
            [Bound(OrderContracts.OrderApiIdentity, Post(Divergent))]);

        var api = Assert.Single(found);
        Assert.Equal("Order API", api.Contract.Owned.Contract.Api.Name.Value);
        Assert.Equal("git", api.Contract.Origin.Source);
        Assert.Equal(["POST /orders"], api.Divergences.Operations.Select(operation => operation.Operation.Value));
    }

    [Fact]
    public void LeavesOutAContractOfAnotherTeam()
    {
        var found = Apis(
            [Read(OrderContracts.OrderApi(), ApiOwner.Of([Payments]))],
            [Bound(OrderContracts.OrderApiIdentity, Post(Divergent))]);

        Assert.Empty(found);
    }

    [Fact]
    public void ComparesOnlyTheFirstContractReadOfAnApi()
    {
        var found = Apis(
            [
                Read(OrderContracts.Unmatchable(OrderContracts.OrderApiIdentity, "x"), ApiOwner.Of([Shop])),
                Read(OrderContracts.OrderApi(), ApiOwner.Of([Shop])),
            ],
            [Bound(OrderContracts.OrderApiIdentity, Post(Divergent))]);

        Assert.Empty(found);
    }

    [Fact]
    public void LeavesOutAnApiWhoseCallCannotBeRead()
    {
        var found = Apis(
            [Read(OrderContracts.OrderApi(), ApiOwner.Of([Shop]))],
            [new FlowCall(new ExchangeReach(OrderContracts.OrderApiIdentity, false), null)]);

        Assert.Empty(found);
    }

    [Fact]
    public void AnUnmatchedFlowReachesNoApiWhileARecordedCallReachesEveryApiItsPathMatches()
    {
        var contracts = new[] { Read(OrderContracts.OrderApi(), ApiOwner.Of([Shop])) };

        Assert.Empty(Apis(contracts, [new FlowCall(new ExchangeReach(null, false), Post(Divergent))]));
        Assert.Single(Apis(contracts, [new FlowCall(new ExchangeReach(null, true), Post(Divergent))]));
    }

    [Fact]
    public void AConformingCallLeavesItsApiOut()
    {
        var found = Apis(
            [Read(OrderContracts.OrderApi(), ApiOwner.Of([Shop]))],
            [Bound(OrderContracts.OrderApiIdentity, Post(Conforming))]);

        Assert.Empty(found);
    }

    [Fact]
    public void AnUnreadableCallOfAnotherApiOrUnmatchedLeavesTheOrderApiListed()
    {
        var found = Apis(
            [Read(OrderContracts.OrderApi(), ApiOwner.Of([Shop]))],
            [
                Bound(OrderContracts.OrderApiIdentity, Post(Divergent)),
                new FlowCall(new ExchangeReach(OrderContracts.ShopApiIdentity, false), null),
                new FlowCall(new ExchangeReach(null, false), null),
            ]);

        var api = Assert.Single(found);
        Assert.Equal("Order API", api.Contract.Owned.Contract.Api.Name.Value);
    }

    [Fact]
    public void AnUnreadableCallDropsOnlyTheApiItReaches()
    {
        var contracts = new[]
        {
            Read(OrderContracts.OrderApi(), ApiOwner.Of([Shop])),
            Read(OrderContracts.ShopApi(), ApiOwner.Of([Shop])),
        };
        var order = Bound(OrderContracts.OrderApiIdentity, Post(Divergent));
        var shop = Bound(OrderContracts.ShopApiIdentity, Basket("500"));

        Assert.Equal(2, Apis(contracts, [order, shop]).Count);

        var api = Assert.Single(Apis(contracts, [order, shop, new FlowCall(new ExchangeReach(OrderContracts.ShopApiIdentity, false), null)]));
        Assert.Equal("Order API", api.Contract.Owned.Contract.Api.Name.Value);
    }

    private static ValueList<ApiFieldDivergences> Apis(FieldContract[] contracts, FlowCall[] calls) =>
        new Foundry.Domain.Design.FieldDivergences(Shop, contracts, calls, new PathDecisions([])).Apis;

    private static FieldContract Read(RestContract contract, ApiOwner owner) =>
        new(new ReadOrigin("git", new ContractDocument("order-api.yaml", string.Empty)), new OwnedContract(owner, contract));

    private static FlowCall Bound(ApiIdentity api, ComparedCall call) => new(new ExchangeReach(api, false), call);

    private static ComparedCall Basket(string status) =>
        new(
            new ObservedCall(
                new ObservedRequest(new CallTarget("POST", "/baskets"), new ObservedInput(string.Empty, null)),
                new ObservedResponse(status, null)),
            new CallTrail(new CallOrigin(null, null), []));

    private static ComparedCall Post(string body) =>
        new(
            new ObservedCall(
                new ObservedRequest(new CallTarget("POST", "/orders"), new ObservedInput(string.Empty, new ObservedBody(body, Json))),
                new ObservedResponse("201", new ObservedBody(Answer, Json))),
            new CallTrail(new CallOrigin(null, null), []));
}
