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

    private void Label(string label, string value) => flows.ANamedLabel(label, value, "Order API", "1.3");
}
