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
            [new CheckFinding(FindingReason.BodyOffContract, Created + " OrderCreated nominal", "payload.currency, payload.amount, headers.correlationId")],
            Findings(DeliveryCheck.BodiesConform, Created, "OrderCreated nominal", "payload: {orderId: ORD-000001, amount: 5000, channel: web}"));

    [Theory]
    [InlineData("CORRELATIONID: 0b9d2f5e-3c0c-4d53-9a34-6d0e5d5b7a10", "")]
    [InlineData("correlationId: not-a-uuid", "headers.correlationId")]
    [InlineData("other: 1", "headers.correlationId")]
    public void A_header_is_held_against_its_schema_whatever_its_case(string headers, string refused) =>
        Assert.Equal(refused, string.Join(", ", Findings(DeliveryCheck.BodiesConform, Created, "OrderCreated nominal",
            "headers: {" + headers + "}, payload: {orderId: ORD-000001, amount: 5, currency: EUR, channel: web}").Select(finding => finding.Detail())));

    [Theory]
    [InlineData("payload: {text: 'see {{ now() }}'}", "payload")]
    [InlineData("payload: 'request.body'", "payload")]
    [InlineData("payload: {text: 'response.code'}", "payload")]
    [InlineData("headers: {a: '{{ uuid() }}', b: 'x,y', c: request.id}, payload: {a: 'x,y'}", "headers.a, headers.b")]
    public void What_Microcks_would_not_send_as_written_blocks_the_delivery_whatever_message_it_is_of(string message, string places)
    {
        var report = Check(Created, "elsewhere", message);

        Assert.Equal([new CheckFinding(FindingReason.NotSentAsWritten, Created + " elsewhere", places)],
            report.Results().Single(result => result.Check == DeliveryCheck.BodiesConform).Findings);
        Assert.True(FindingReason.NotSentAsWritten.Fails());
    }

    [Fact]
    public void An_operation_the_contract_does_not_declare_is_named() =>
        Assert.Equal(
            [new CheckFinding(FindingReason.UnknownOperation, "examples/orders-events-1.0.0.examples.yaml", "SUBSCRIBE orders/lost")],
            Findings(DeliveryCheck.OperationKeysConform, "SUBSCRIBE orders/lost", "OrderCreated nominal", Valid));

    [Fact]
    public void An_example_that_names_no_message_is_not_judged() =>
        Assert.Empty(Findings(DeliveryCheck.BodiesConform, Created, "elsewhere", "payload: {amount: 5000}"));

    [Theory]
    [InlineData("properties: {a: {type: string}}, additionalProperties: false", "{a: x}", "")]
    [InlineData("properties: {a: {type: string}}, additionalProperties: false", "{a: x, b: y}", "payload.b")]
    [InlineData("additionalProperties: {type: integer}", "{b: 1}", "")]
    [InlineData("additionalProperties: {type: integer}", "{b: y}", "payload.b")]
    [InlineData("properties: {a: {const: x}}", "{a: y}", "payload.a")]
    [InlineData("properties: {a: {const: x, enum: [x, y]}}", "{a: y}", "payload.a")]
    [InlineData("properties: {a: {enum: [x, y], const: x}}", "{a: y}", "payload.a")]
    public void What_the_contract_says_of_other_properties_and_constants_is_held(string rules, string payload, string refused) =>
        Assert.Equal(refused, Refused($"payload: {{type: object, {rules}}}", $"payload: {payload}"));

    [Fact]
    public void A_header_written_without_value_is_held_as_an_empty_text() =>
        Assert.Equal("headers.trace", Refused("headers: {type: object, properties: {trace: {type: string, minLength: 1}}}, payload: {type: object}", "headers: {trace: null}, payload: {}"));

    [Fact]
    public void A_header_whose_rule_cannot_be_evaluated_is_not_refused() =>
        Assert.Equal(string.Empty, Refused("headers: {type: object, properties: {trace: {type: string, pattern: '('}}}, payload: {type: object}", "headers: {trace: x}, payload: {}"));

    private static string Refused(string declared, string message)
    {
        var contract = new ContractDocument("orders-events.yaml",
            "asyncapi: 2.6.0\ninfo: {title: orders-events, version: 1.0.0}\nchannels: {orders: {subscribe: {message: {name: M, " + declared + "}}}}\n");
        var report = new ParsedDeliveryChecks().Check(Candidate(contract, "SUBSCRIBE orders", "M nominal", message));
        return string.Join(", ", report.Results().Single(result => result.Check == DeliveryCheck.BodiesConform).Findings.Select(finding => finding.Detail()));
    }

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
