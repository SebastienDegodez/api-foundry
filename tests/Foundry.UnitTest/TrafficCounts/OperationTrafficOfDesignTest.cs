using Foundry.Application.Design;
using Foundry.Application.Design.Published;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.UnitTest.Catalogue;

namespace Foundry.UnitTest.TrafficCounts;

/// <summary>
/// The calls Test design counts of each operation and of each field of its request for the catalogue (EP-001-S11, FR-103),
/// at the use-case level: the replicas of a team space add up over the hours still in the window, only the fields of the
/// body of a request are told, and an API several team spaces counted keeps the counts of the one that counted the most
/// calls of it. The counts are the in-memory shared volume; the scenarios of the catalogue cover the page itself
/// (operation-traffic.feature).
/// </summary>
public sealed class OperationTrafficOfDesignTest
{
    private static readonly DateTimeOffset Earlier = new(2026, 12, 9, 6, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Later = new(2026, 12, 9, 7, 0, 0, TimeSpan.Zero);
    private static readonly ApiIdentity Refunds = ApiIdentity.Of("acme-payments", "2.3.0");
    private static readonly ApiIdentity Orders = ApiIdentity.Of("acme-orders", "1.2.0");
    private static readonly OperationKey Create = new("POST /refunds");
    private static readonly OperationKey Cancel = new("POST /refunds/{refundId}/cancel");

    private readonly SharedCountsVolume volume = new();

    [Fact]
    public async Task The_replicas_of_a_team_space_add_up_over_the_hours_of_the_window()
    {
        Count(
            "payments-team",
            "replica-0",
            (Refunds, Earlier, [Calls(Create, 10), Field(Create, "request", 8, "amount")]),
            (Refunds, Later, [Calls(Create, 5), Field(Create, "request", 5, "amount")]));
        Count("payments-team", "replica-1", Refunds, Later, Calls(Create, 3), Field(Create, "request", 1, "amount"), Calls(Cancel, 2));

        var counted = Assert.Single(await Handle(Earlier));

        Assert.Equal(Refunds, counted.Api);
        var operations = counted.Operations.OrderBy(operation => operation.Operation, StringComparer.Ordinal).ToList();
        Assert.Equal(["POST /refunds:18", "POST /refunds/{refundId}/cancel:2"], operations.Select(operation => $"{operation.Operation}:{operation.Calls}"));
        Assert.Equal([new PublishedFieldCallCount("amount", 14)], operations[0].Fields);
        Assert.Empty(operations[1].Fields);
    }

    [Fact]
    public async Task The_calls_of_each_caller_add_up_over_the_replicas_and_the_hours_of_the_window_operation_by_operation()
    {
        Count(
            "payments-team",
            "replica-0",
            (Refunds, Earlier, [Calls(Create, 10), Caller(Create, "checkout-service", 7)]),
            (Refunds, Later, [Calls(Create, 5), Caller(Create, "checkout-service", 4), Caller(Create, "orders-service", 1)]));
        Count("payments-team", "replica-1", Refunds, Later, Calls(Create, 3), Caller(Create, "checkout-service", 2), Calls(Cancel, 2), Caller(Cancel, "orders-service", 2));

        var operations = Assert.Single(await Handle(Earlier)).Operations.ToDictionary(operation => operation.Operation, StringComparer.Ordinal);

        Assert.Equal(
            [new PublishedCallerCallCount("checkout-service", 13), new PublishedCallerCallCount("orders-service", 1)],
            operations["POST /refunds"].Callers.OrderBy(caller => caller.Caller, StringComparer.Ordinal));
        Assert.Equal([new PublishedCallerCallCount("orders-service", 2)], operations["POST /refunds/{refundId}/cancel"].Callers);
    }

    [Fact]
    public async Task An_hour_that_ended_before_the_window_is_not_counted_and_an_API_counted_only_then_is_not_told()
    {
        Count("payments-team", "replica-0", (Refunds, Earlier, [Calls(Create, 10)]), (Refunds, Later, [Calls(Create, 4)]));
        Count("orders-team", "replica-0", Orders, Earlier, Calls(new OperationKey("POST /orders"), 7));

        var counted = Assert.Single(await Handle(Later));

        Assert.Equal(Refunds, counted.Api);
        Assert.Equal(4, Assert.Single(counted.Operations).Calls);
    }

    [Fact]
    public async Task Only_the_fields_of_the_body_of_the_request_are_told_written_with_a_dot_between_names()
    {
        Count(
            "payments-team",
            "replica-0",
            Refunds,
            Later,
            Calls(Create, 6),
            Field(Create, "request", 6, "metadata", "source"),
            Field(Create, "response", 6, "refundId"));

        var operation = Assert.Single(Assert.Single(await Handle(Earlier)).Operations);

        Assert.Equal([new PublishedFieldCallCount("metadata.source", 6)], operation.Fields);
    }

    [Theory]
    [InlineData("payments-team", "risk-team")]
    [InlineData("risk-team", "payments-team")]
    public async Task An_API_two_team_spaces_counted_keeps_the_counts_of_the_one_that_counted_the_most_calls(string busiest, string other)
    {
        Count(busiest, "replica-0", Refunds, Later, Calls(Create, 9), Calls(Cancel, 3), Field(Create, "request", 9, "amount"));
        Count(other, "replica-0", Refunds, Later, Calls(Create, 11), Field(Create, "request", 2, "amount"));

        var operations = Assert.Single(await Handle(Earlier)).Operations;

        Assert.Equal(12, operations.Sum(operation => operation.Calls));
        Assert.Equal([new PublishedFieldCallCount("amount", 9)], operations.Single(operation => operation.Operation == Create.Value).Fields);
    }

    [Fact]
    public async Task At_equal_calls_the_team_space_first_in_the_order_of_their_names_stays()
    {
        Count("risk-team", "replica-0", Refunds, Later, Calls(Create, 5), Field(Create, "request", 1, "amount"));
        Count("payments-team", "replica-0", Refunds, Later, Calls(Create, 5), Field(Create, "request", 4, "amount"));

        var operation = Assert.Single(Assert.Single(await Handle(Earlier)).Operations);

        Assert.Equal([new PublishedFieldCallCount("amount", 4)], operation.Fields);
    }

    [Fact]
    public async Task Each_API_is_told_once_beside_the_others_from_its_own_team_space()
    {
        Count("payments-team", "replica-0", Refunds, Later, Calls(Create, 5));
        Count("orders-team", "replica-0", Orders, Later, Calls(new OperationKey("POST /orders"), 7));

        Assert.Equal(
            ["acme-orders 1.2.0:7", "acme-payments 2.3.0:5"],
            (await Handle(Earlier)).Select(api => $"{api.Api.DisplayName()}:{api.Operations.Sum(operation => operation.Calls)}").Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task No_counts_tell_no_API()
    {
        Assert.Empty(await Handle(Earlier));
    }

    private async Task<IReadOnlyList<PublishedApiOperationCalls>> Handle(DateTimeOffset oldestKept) =>
        await new OperationTrafficOfDesign(volume).CountSinceAsync(oldestKept, TestContext.Current.CancellationToken);

    /// <summary>The counts one replica of the team space kept for the API in one hour.</summary>
    private void Count(string team, string replica, ApiIdentity api, DateTimeOffset hour, params KeyValuePair<ICountedTraffic, CallCount>[] counted) =>
        Count(team, replica, (api, hour, counted));

    /// <summary>The counts one replica of the team space kept, for each API in each hour.</summary>
    private void Count(string team, string replica, params (ApiIdentity Api, DateTimeOffset Hour, KeyValuePair<ICountedTraffic, CallCount>[] Counted)[] hours) =>
        volume.Save(ReplicaTrafficCounts.Recall(new TeamSpaceId(team), new ReplicaId(replica), new CountedReceptions(
            new CountedPeriod(new CountingSince(Earlier), Later.AddMinutes(10)),
            HourlyCounts.Of(hours.Select(hour => KeyValuePair.Create(new ApiHour(hour.Api, CountedHour.Of(hour.Hour)), ApiTrafficCounts.Of(hour.Counted)))))));

    private static KeyValuePair<ICountedTraffic, CallCount> Calls(OperationKey operation, int calls) =>
        KeyValuePair.Create<ICountedTraffic, CallCount>(new CountedOperation(operation), new CallCount(calls));

    private static KeyValuePair<ICountedTraffic, CallCount> Caller(OperationKey operation, string caller, int calls) =>
        KeyValuePair.Create<ICountedTraffic, CallCount>(new CountedCaller(operation, new CallerName(caller)), new CallCount(calls));

    private static KeyValuePair<ICountedTraffic, CallCount> Field(OperationKey operation, string part, int calls, params string[] path) =>
        KeyValuePair.Create<ICountedTraffic, CallCount>(new CountedField(operation, new BodyFieldPlace(part, new FieldPath([.. path]))), new CallCount(calls));
}
