using Foundry.Application.Catalogue;
using Foundry.Application.ContractAudits.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Catalogue;

/// <summary>
/// The traffic of the operations a pass keeps beside their description (EP-001-S11, FR-103): each operation described gets
/// its calls counted, and once observed each field of the body of its request its calls, zero for one no call carried;
/// a parameter, which the counts do not cover, and a field of the items of an array, which they do not walk, get none.
/// The scenarios of operation-traffic.feature cover the page itself.
/// </summary>
public sealed class OperationsTrafficTest
{
    private static readonly DateTimeOffset Pass = new(2026, 12, 9, 8, 30, 0, TimeSpan.Zero);
    private static readonly ApiIdentity Payments = ApiIdentity.Of("acme-payments", "2.3.0");

    private static readonly CatalogueOperationDescription Described = new(
    [
        new CatalogueOperation("POST /refunds", "refunds.create", null,
        [
            Field("Idempotency-Key", "header"),
            Field("amount", "body"),
            Field("metadata.source", "body"),
            Field("lines[].sku", "body"),
            Field("currency", "body"),
        ]),
        new CatalogueOperation("GET /refunds/{refundId}", "refunds.get", null, [Field("refundId", "path")]),
        new CatalogueOperation("POST /refunds/{refundId}/cancel", "refunds.cancel", null, []),
    ]);

    [Fact]
    public void An_operation_observed_tells_each_field_of_the_body_of_its_request_zero_for_one_no_call_carried()
    {
        var traffic = OperationsTraffic.Of(Pass, Described, Observed(
            new ObservedOperationTraffic("POST /refunds", 40,
            [
                new ObservedFieldTraffic("amount", 40),
                new ObservedFieldTraffic("metadata.source", 3),
                new ObservedFieldTraffic("lines", 12),
            ])));

        var create = Assert.IsType<OperationTraffic>(traffic.Of("POST /refunds"));

        Assert.Equal(Pass, traffic.CountedAt);
        Assert.True(create.IsObserved());
        Assert.Equal(40, create.Calls);
        Assert.Equal([new FieldTraffic("amount", 40), new FieldTraffic("metadata.source", 3), new FieldTraffic("currency", 0)], create.Fields);
    }

    [Fact]
    public void The_services_seen_calling_an_operation_come_the_most_calls_first_then_by_name_the_rest_of_no_named_caller()
    {
        var traffic = OperationsTraffic.Of(Pass, Described, Observed(
            new ObservedOperationTraffic("POST /refunds", 40, [])
            {
                Callers = [new("orders-service", 12), new("checkout-service", 3), new("audit-service", 12), new("batch-service", 3)],
            },
            new ObservedOperationTraffic("GET /refunds/{refundId}", 0, []) { Callers = [new("orders-service", 1)] }));

        var create = Assert.IsType<OperationTraffic>(traffic.Of("POST /refunds"));
        var get = Assert.IsType<OperationTraffic>(traffic.Of("GET /refunds/{refundId}"));

        Assert.Equal(
            [new ConsumerTraffic("audit-service", 12), new ConsumerTraffic("orders-service", 12), new ConsumerTraffic("batch-service", 3), new ConsumerTraffic("checkout-service", 3)],
            create.Consumers);
        Assert.Equal(10, create.Unidentified());
        Assert.Equal((0, 0), (get.Consumers.Count, get.Unidentified()));
    }

    [Fact]
    public void An_operation_no_call_reached_is_not_observed_and_tells_no_field()
    {
        var traffic = OperationsTraffic.Of(Pass, Described, Observed(
            new ObservedOperationTraffic("POST /refunds", 40, []),
            new ObservedOperationTraffic("GET /refunds/{refundId}", 0, [new ObservedFieldTraffic("refundId", 0)])));

        var get = Assert.IsType<OperationTraffic>(traffic.Of("GET /refunds/{refundId}"));
        var cancel = Assert.IsType<OperationTraffic>(traffic.Of("POST /refunds/{refundId}/cancel"));

        Assert.False(get.IsObserved());
        Assert.Empty(get.Fields);
        Assert.False(cancel.IsObserved());
        Assert.Equal(0, cancel.Calls);
        Assert.Equal(1, traffic.ObservedOperations());
    }

    [Fact]
    public void An_API_never_counted_tells_each_operation_described_unobserved()
    {
        var traffic = OperationsTraffic.Of(Pass, Described, null);

        Assert.Equal(["POST /refunds", "GET /refunds/{refundId}", "POST /refunds/{refundId}/cancel"], traffic.Operations.Select(operation => operation.Key));
        Assert.Equal(0, traffic.ObservedOperations());
        Assert.Null(traffic.Of("DELETE /refunds/{refundId}"));
    }

    [Fact]
    public void A_count_of_an_operation_the_contract_no_longer_describes_is_not_kept()
    {
        var traffic = OperationsTraffic.Of(Pass, Described, Observed(new ObservedOperationTraffic("DELETE /refunds/{refundId}", 7, [])));

        Assert.Equal(3, traffic.Operations.Count);
        Assert.Null(traffic.Of("DELETE /refunds/{refundId}"));
    }

    private static ObservedApiTraffic Observed(params ObservedOperationTraffic[] operations) => new(Payments, operations);

    private static CatalogueField Field(string name, string place) => new(name, place, new CatalogueFieldType("string", null, null, null), false,
        new CatalogueFieldRules([], null, null, null, null, null, null, null));
}
