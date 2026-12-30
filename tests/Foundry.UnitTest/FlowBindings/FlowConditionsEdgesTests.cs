using static Foundry.Application.Design.TrafficFlowBindingsViewModel;

namespace Foundry.UnitTest.FlowBindings;

/// <summary>
/// The edges flow-conditions.feature leaves open (E2.4): what the labels of an API announce together, a blank label, a
/// label at the bound of <c>TrafficFlows.Longest</c>, a HAR call counted nowhere. These cases drive the same steps and
/// doubles.
/// </summary>
public sealed class FlowConditionsEdgesTests
{
    private readonly FlowBindingSteps flows = new();

    public FlowConditionsEdgesTests()
    {
        flows.TwoCommonApis();
    }

    [Fact]
    public async Task The_host_declared_alone_is_announced_alone()
    {
        Label("foundry-service-host", "Orders.Local:8443");
        flows.AMappingLine("orders-svc", "Order API", "1.3");

        await flows.TheApiAnnouncesItsCorrespondences("Order API", "1.3", "microcks-host:orders.local", "team-mapping:orders-svc");
    }

    [Fact]
    public async Task The_service_and_the_host_declared_together_are_both_announced()
    {
        Label("foundry-service-name", "Gate_Way");
        Label("foundry-service-host", "orders.local");

        await flows.TheApiAnnouncesItsCorrespondences("Order API", "1.3", "microcks-label:gate-way", "microcks-host:orders.local");
    }

    [Fact]
    public async Task A_blank_host_and_a_blank_version_declare_nothing()
    {
        Label("foundry-service-name", "orders-svc");
        Label("foundry-service-host", " ");
        Label("foundry-service-version", " ");

        await flows.TheApiAnnouncesItsCorrespondences("Order API", "1.3", "service-name:order-api", "microcks-label:orders-svc");
    }

    [Fact]
    public async Task A_version_of_255_characters_binds_its_calls()
    {
        var version = new string('1', 255);
        Label("foundry-service-version", version);

        flows.AVersionIsRead("order-api", version, 2, "/orders/C-1");

        await flows.TheFlowIsBound("order-api", "Order API", "1.3", "un label Microcks", 2);
    }

    [Fact]
    public async Task A_label_too_long_beside_a_host_binds_nothing_not_even_by_the_host_or_the_name()
    {
        Label("foundry-service-name", new string('s', 256));
        Label("foundry-service-host", "orders.local");

        flows.AServiceIsReadOnAHost("order-api", 2, "/orders/C-1", "orders.local");

        await flows.NoFlowIsBound();
    }

    [Fact]
    public async Task A_har_call_is_neither_listed_nor_counted_among_the_unnamed()
    {
        flows.KarimImportsAHarFile("/orders/C-1");
        flows.AnUnnamedServiceIsReadOnAHost(3, "/orders/C-1", "orders.local");

        await flows.NoFlowIsBound();
        await flows.UnnamedExchangesAreCounted(3);
    }

    [Fact]
    public async Task The_same_service_bound_by_a_label_and_by_a_line_is_listed_under_each_rule()
    {
        Label("foundry-service-host", "orders.local");
        flows.AMappingLine("gateway", "Order API", "1.3");

        flows.AServiceIsReadOnAHost("gateway", 2, "/orders/C-1", "orders.local");
        flows.AServiceIsReadOnAHost("gateway", 1, "/orders/C-1", "other.local");

        await flows.TheApiListsItsFlows("Order API", "1.3", new BoundFlowView("gateway", "microcks-label", 2), new BoundFlowView("gateway", "team-mapping", 1));
    }

    [Fact]
    public async Task The_unmatched_calls_of_one_host_are_one_row_whatever_its_port_and_its_case()
    {
        flows.AServiceIsReadOnAHost("gateway", 1, "/orders/C-1", "Orders.Local:8443");
        flows.AServiceIsReadOnAHost("GATEWAY", 1, "/orders/C-1", "orders.local");
        flows.AServiceIsReadOnAHost("gateway", 2, "/orders/C-1", "orders.local");

        await flows.TheUnmatchedTrafficIs(new UnmatchedFlowView("gateway", "orders.local:8443", 4, null));
    }

    [Fact]
    public async Task The_unmatched_calls_without_a_host_and_those_of_a_url_are_rows_of_their_own()
    {
        flows.AVersionIsRead("gateway", "1.0.0", 1, "/orders/C-1");
        flows.AServiceIsReadOnAHost("gateway", 2, "/orders/C-1", "https://orders.local");
        flows.AServiceIsReadOnAHost("gateway", 3, "/orders/C-1", "https://pay.local");

        await flows.TheUnmatchedTrafficIs(
            new UnmatchedFlowView("gateway", null, 1, null),
            new UnmatchedFlowView("gateway", "https://orders.local", 2, null),
            new UnmatchedFlowView("gateway", "https://pay.local", 3, null));
    }

    [Fact]
    public async Task Each_host_of_a_service_names_it_as_it_was_first_observed()
    {
        flows.AServiceIsReadOnAHost("Gate_Way", 1, "/orders/C-1", "orders.local");
        flows.AServiceIsReadOnAHost("gate-way", 2, "/orders/C-1", "pay.local");

        await flows.TheUnmatchedTrafficIs(
            new UnmatchedFlowView("Gate_Way", "orders.local", 1, null), new UnmatchedFlowView("Gate_Way", "pay.local", 2, null));
    }

    [Fact]
    public async Task A_service_called_on_more_hosts_than_are_listed_leaves_the_later_services_in_the_list()
    {
        List<string> hosts = [.. Enumerable.Range(1, 101).Select(host => $"host-{host}.local")];
        hosts.ForEach(host => flows.AServiceIsReadOnAHost("gateway", 1, "/points/L-7", host));
        flows.AServiceIsReadOnAHost("billing", 2, "/points/L-7", "billing.local");
        flows.AServiceIsReadOnAHost("billing", 3, "/points/L-7", "spare.local");

        await flows.TheUnmatchedTrafficIs(
        [
            new UnmatchedFlowView("gateway", "host-1.local", 1, null),
            new UnmatchedFlowView("billing", "billing.local", 2, null),
            .. hosts.Skip(1).Take(98).Select(host => new UnmatchedFlowView("gateway", host, 1, null)),
        ]);
        await flows.TheUnmatchedTrafficIsBounded(100, "gateway", "gateway", 3);
    }

    [Fact]
    public async Task The_bound_calls_of_several_hosts_stay_one_flow()
    {
        flows.AServiceIsReadOnAHost("order-api", 1, "/orders/C-1", "orders.local");
        flows.AServiceIsReadOnAHost("order-api", 2, "/orders/C-1", "other.local");

        await flows.TheApiListsItsFlows("Order API", "1.3", new BoundFlowView("order-api", "service-name", 3));
    }

    [Fact]
    public async Task A_url_as_host_is_ignored_and_the_version_beside_still_asked_for()
    {
        Label("foundry-service-host", "https://orders.local");
        Label("foundry-service-version", "1.3.0");

        await flows.TheApiAnnouncesItsCorrespondences("Order API", "1.3", "microcks-label:order-api", "microcks-version:1.3.0");
    }

    private void Label(string label, string value) => flows.ANamedLabel(label, value, "Order API", "1.3");
}
