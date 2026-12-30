using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Checks;

namespace Foundry.UnitTest.EventExamples;

/// <summary>What the checks of the delivery and the editor of an example say of the messages of an AsyncAPI contract.</summary>
public sealed class MessageChecksTest
{
    private const string Created = "SUBSCRIBE orders/created";

    private const string Valid = "headers: {correlationId: 0b9d2f5e-3c0c-4d53-9a34-6d0e5d5b7a10}, payload: {orderId: ORD-000001, amount: 5, currency: EUR, channel: web}";

    [Fact]
    public void A_message_the_contract_accepts_passes_every_check() =>
        Assert.All(Check(Created, "OrderCreated nominal", Valid).Results(), result => Assert.Empty(result.Findings));

    [Fact]
    public void The_fields_the_contract_refuses_are_named_as_those_of_the_message() =>
        Assert.Equal(
            [new CheckFinding(FindingReason.BodyOffContract, Created + " OrderCreated nominal", "payload.currency, payload.amount")],
            Findings(DeliveryCheck.BodiesConform, Created, "OrderCreated nominal", "payload: {orderId: ORD-000001, amount: 5000, channel: web}"));

    [Fact]
    public void An_operation_the_contract_does_not_declare_is_named() =>
        Assert.Equal(
            [new CheckFinding(FindingReason.UnknownOperation, "examples/orders-events-1.0.0.examples.yaml", "SUBSCRIBE orders/lost")],
            Findings(DeliveryCheck.OperationKeysConform, "SUBSCRIBE orders/lost", "OrderCreated nominal", Valid));

    [Fact]
    public void An_example_that_names_no_message_is_not_judged() =>
        Assert.Empty(Findings(DeliveryCheck.BodiesConform, Created, "elsewhere", "payload: {amount: 5000}"));

    private static ValueList<CheckFinding> Findings(DeliveryCheck check, string operation, string example, string message) =>
        Check(operation, example, message).Results().Single(result => result.Check == check).Findings;

    private static CheckReport Check(string operation, string example, string message) =>
        new ParsedDeliveryChecks().Check(Candidate(OrdersEvents.Second(), operation, example, message));

    private static DeliveryCandidate Candidate(ContractDocument contract, string operation, string example, string message) =>
        new(new DeliveryContent(new ProposedContent(
                new ProposalSubject(ApiIdentity.Of("orders-events", "1.0.0"), new FileStem("orders-events-1.0.0")), new ProposedFiles([File(operation, example, message)]), new CoverageReport([])),
            new PullRequestText("foundry: examples", string.Empty)), new SourceContract(contract.Name, contract.Content));

    private static ProposedFile File(string operation, string example, string message) => new("examples/orders-events-1.0.0.examples.yaml", $$"""
        apiVersion: mocks.microcks.io/v1alpha1
        kind: APIExamples
        metadata: {name: orders-events, version: 1.0.0}
        operations:
          {{operation}}:
            {{example}}:
              eventMessage: { {{message}} }
        """);
}
