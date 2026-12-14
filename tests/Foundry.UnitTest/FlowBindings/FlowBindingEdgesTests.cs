namespace Foundry.UnitTest.FlowBindings;

/// <summary>
/// The edges of the flow bindings that flow-binding.feature leaves open (E2.4, §14): a line of mappings.yaml that names a
/// known API, a blank label, a name at the bound of <c>TrafficFlows.Longest</c>, Microcks silent while the repository
/// gives the contract. These cases drive the same steps and doubles.
/// </summary>
public sealed class FlowBindingEdgesTests
{
    private readonly FlowBindingSteps flows = new();

    [Fact]
    public async Task AFlowTwoLinesBindToTwoKnownApisIsUnmatchedWithoutNamingAnUnknownApi()
    {
        flows.TwoCommonApis();
        flows.AMappingLine("orders-svc", "Order API", "1.3");
        flows.AMappingLine("orders-svc", "API Pastry", "2.0");

        flows.TheCollectorExportsOnAHost(2, "/orders/C-1042", "orders-svc", "orders.preprod.local");

        await flows.TheUnmatchedTrafficListsTheFlow("orders-svc", "orders.preprod.local", 2);
    }

    [Fact]
    public async Task ABlankLabelNamesNoCorrespondence()
    {
        flows.TwoCommonApis();
        flows.ALabel(" ", "Order API", "1.3");
        flows.AMappingLine("orders-svc", "Order API", "1.3");

        await flows.TheApiAnnouncesItsCorrespondences("Order API", "1.3", "service-name:order-api", "team-mapping:orders-svc");
    }

    [Fact]
    public async Task ALabelOf255CharactersBindsItsFlow()
    {
        var service = new string('s', 255);
        flows.TwoCommonApis();
        flows.ALabel(service, "Order API", "1.3");

        flows.TheCollectorExports(1, "/orders/C-1042", service);

        await flows.TheFlowIsBound(service, "Order API", "1.3", "un label Microcks", 1);
    }

    [Fact]
    public async Task ALabelOf256CharactersBindsNothingEvenWhenItReadsTheKeyOfAnObservedFlow()
    {
        var service = new string('s', 253) + "-x";
        flows.TwoCommonApis();
        flows.ALabel(new string('s', 253) + "--x", "Order API", "1.3");

        flows.TheCollectorExports(1, "/orders/C-1042", service);

        await flows.NoFlowIsBound();
    }

    [Fact]
    public async Task WhileMicrocksIsSilentTheContractOfTheRepositoryStillBindsByName()
    {
        flows.OrderApiInBothSources();
        flows.MicrocksStopsAnswering();

        flows.TheCollectorExports(1, "/orders/C-1042", "Order API");

        await flows.TheFlowIsBound("Order API", "Order API", "1.3", "son service.name", 1);
    }
}
