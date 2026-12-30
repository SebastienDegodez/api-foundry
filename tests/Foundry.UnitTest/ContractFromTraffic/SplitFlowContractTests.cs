using Foundry.Application.Proposal;
using Foundry.Domain.Contract;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.UnitTest.ContractCorrection;
using Foundry.UnitTest.FlowBindings;
using Foundry.UnitTest.NominalExamples;
using Foundry.UnitTest.PathPatternDecisions;

namespace Foundry.UnitTest.ContractFromTraffic;

/// <summary>
/// The contract of a service whose calls go to several contracts by their host (E2.4): only the calls no label binds are
/// consolidated, and a service whose every call is bound has a contract.
/// </summary>
public sealed class SplitFlowContractTests
{
    private static readonly TeamSpaceId Team = new("orders-team");
    private static readonly ApiIdentity OrderApi = ApiIdentity.Of("Order API", "1.3");
    private static readonly ApiIdentity BillingApi = ApiIdentity.Of("Billing API", "1.0");

    private readonly OrdersTraffic traffic = new();
    private readonly CorrectionSources sources = new();
    private readonly InMemoryContractReader contracts = new();

    public SplitFlowContractTests()
    {
        Import(OrderApi, "Order API-1.3.yaml", "GET /orders");
        sources.Label(OrderApi, "foundry-service-host=orders.local");
        Read(2, "/orders", "orders.local");
    }

    [Fact]
    public async Task Only_the_calls_no_label_binds_are_consolidated()
    {
        Read(3, "/invoices", "billing.local");

        var contract = await Consolidated();

        Assert.Equal([("/invoices", 3)], contract.ToConfirm.Select(pattern => (pattern.Pattern, pattern.Calls)));
    }

    [Fact]
    public async Task A_service_whose_every_call_is_bound_has_a_contract()
    {
        var refusal = await Assert.ThrowsAsync<ProposedFlowBoundException>(async () => await Consolidated());

        Assert.Equal([OrderApi], refusal.Apis);
    }

    [Fact]
    public async Task Every_contract_the_calls_are_bound_to_is_named_once()
    {
        Import(BillingApi, "Billing API-1.0.yaml", "GET /invoices");
        sources.Label(BillingApi, "foundry-service-host=billing.local");
        Read(1, "/invoices", "billing.local");
        Read(1, "/orders", "orders.local");

        var refusal = await Assert.ThrowsAsync<ProposedFlowBoundException>(async () => await Consolidated());

        Assert.Equal([OrderApi, BillingApi], refusal.Apis);
    }

    private void Import(ApiIdentity api, string artifact, string operation)
    {
        sources.ImportApi(api, artifact, "contrat " + api.DisplayName(), new ContractOutline(api, new OutlineBody(
            new OperationOutlines([]), new ContractTerms(new Foundry.Domain.Contract.ContractReferences([], []), new PropertyNames([])))));
        contracts.Prepare(artifact, ContractMother.RestContract(api.DisplayName(), [new OperationKey(operation)]));
    }

    private void Read(int reads, string path, string host) =>
        traffic.Append(Team, FlowReads.Of(reads, path, new ReadBy("gateway", host, null)));

    private ValueTask<ConsolidatedContractViewModel> Consolidated() =>
        new TrafficDesign(traffic, sources, contracts, new InMemoryPathDecisions()).Consolidate
            .ConsolidateAsync(Team, "gateway", TestContext.Current.CancellationToken);
}
