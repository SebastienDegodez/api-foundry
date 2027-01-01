using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Checks;

namespace Foundry.UnitTest.GrpcExamples;

/// <summary>What the checks of the delivery say of the examples of a gRPC service, the ones a person wrote included.</summary>
public sealed class GrpcChecksTest
{
    private const string Fields = """
        oneof destination { string iban = 7; string wallet = 8; } oneof channel { int32 desk = 9; int32 phone = 10; }
        bytes proof = 11; map<string, bool> labels = 12; google.protobuf.Struct details = 13; google.protobuf.Value other = 14;
        int64 cents = 15; uint64 weight = 16; google.protobuf.Empty nothing = 17; string renamed_one = 18 [json_name = "ref"]; repeated RefundReason others = 19;
        message Inner { oneof destination { string iban = 1; string wallet = 2; } } Inner inner = 20; repeated Inner all = 21; map<string, Inner> named = 22;
        """;

    [Theory]
    [InlineData("reason: REFUND_REASON_DAMAGED, iban: a, desk: 1", "")]
    [InlineData("iban: a, wallet: b", "request.wallet")]
    [InlineData("iban: a, wallet: 5", "request.wallet")]
    [InlineData("desk: 1, phone: 2", "request.phone")]
    [InlineData("inner: {iban: a}, all: [{iban: a}, {iban: a, wallet: b}], named: {k: {wallet: b, iban: a}}", "request.all[1].wallet, request.named.k.wallet")]
    [InlineData("lost: 1", "request.lost")]
    [InlineData("ref: a", "")]
    [InlineData("renamedOne: a", "request.renamedOne")]
    [InlineData("proof: QUJDRA==", "")]
    [InlineData("proof: é", "request.proof")]
    [InlineData("proof: QUJDRA===", "request.proof")]
    [InlineData("labels: {a: true}", "")]
    [InlineData("labels: {a: 5}", "request.labels.a")]
    [InlineData("details: {a: 1}", "")]
    [InlineData("details: 1", "request.details")]
    [InlineData("other: 12", "")]
    [InlineData("other: [a]", "")]
    [InlineData("nothing: {}", "")]
    [InlineData("nothing: {a: 1}", "request.nothing.a")]
    [InlineData("others: [REFUND_REASON_DAMAGED, PERDU]", "request.others[1]")]
    [InlineData("cents: '1234567890123456789'", "")]
    [InlineData("cents: '12345678901234567890'", "request.cents")]
    [InlineData("weight: '12345678901234567890'", "")]
    [InlineData("weight: '123456789012345678901'", "request.weight")]
    public void What_the_contract_refuses_is_named_at_its_place(string sent, string places) =>
        Assert.Equal(places, string.Join(", ", Details(FindingReason.BodyOffContract, sent, "city: Lyon")));

    [Fact]
    public void What_the_contract_refuses_in_the_answer_is_named_too() =>
        Assert.Equal(["city"], Details(FindingReason.BodyOffContract, "iban: a", "city: 12"));

    [Fact]
    public void A_second_member_of_a_choice_in_the_answer_is_named_too()
    {
        var report = Check("  Echo:\n    a: {request: {body: {}}, response: {status: '200', mediaType: application/json, body: {iban: a, wallet: b}}}\n");

        Assert.Equal(["wallet"], Details(report, FindingReason.BodyOffContract));
    }

    // Two requests protobuf sends alike always get the first example: the second is named.
    [Theory]
    [InlineData("{paymentId: ''}", "{}", true)]
    [InlineData("{proof: ''}", "{}", true)]
    [InlineData("{paymentId: null}", "{}", true)]
    [InlineData("{reason: 2}", "{reason: REFUND_REASON_DAMAGED}", true)]
    [InlineData("{reason: 0}", "{}", true)]
    [InlineData("abc", "{}", true)]
    [InlineData("{paymentId: x}", "{}", false)]
    [InlineData("{reason: 7}", "{}", false)]
    [InlineData("{reason: PERDU}", "{}", false)]
    [InlineData("{lost: 1}", "{}", false)]
    [InlineData("{others: [REFUND_REASON_DAMAGED]}", "{}", false)]
    [InlineData("{labels: {a: true}}", "{}", false)]
    public void Requests_the_mock_cannot_tell_apart_are_named(string first, string second, bool alike)
    {
        var report = Check($"  CreateRefund:\n    a: {{request: {{body: {first}}}}}\n    b: {{request: {{body: {second}}}}}\n");

        Assert.Equal(alike ? ["a"] : [], Details(report, FindingReason.SameArgumentsAsBefore));
    }

    [Theory]
    [InlineData("city: '{{ now() }}'")]
    [InlineData("data: {city: '{{ uuid() }}'}")]
    public void An_answer_the_mock_would_evaluate_is_named(string received) =>
        Assert.Single(Details(FindingReason.NotAnsweredAsWritten, "iban: a", received));

    [Theory]
    [InlineData("request: {body: {iban: a}}, response: '{{ now() }}'")]
    [InlineData("request: '{{ now() }}', response: {status: '200', mediaType: application/json, body: {city: a}}")]
    public void A_message_that_is_no_object_is_not_read(string exchange) =>
        Assert.Empty(Details(Check($"  CreateRefund:\n    a: {{{exchange}}}\n"), FindingReason.NotAnsweredAsWritten));

    [Fact]
    public void A_method_the_service_does_not_give_examples_of_is_unknown()
    {
        var report = Check("  WatchRefunds:\n    a: {request: {body: {}}}\n  CreateRefund:\n    a: {request: {body: {}}}\n");

        Assert.Equal(["WatchRefunds"], report.Results().Single(result => result.Check == DeliveryCheck.OperationKeysConform).Findings.Select(finding => finding.Detail()));
    }

    private static IEnumerable<string> Details(FindingReason reason, string sent, string received) =>
        Details(Check($"  CreateRefund:\n    a:\n      request: {{body: {{{sent}}}}}\n      response: {{status: '200', mediaType: application/json, body: {{{received}}}}}\n"), reason);

    private static IEnumerable<string> Details(CheckReport report, FindingReason reason) =>
        report.Results().Single(result => result.Check == DeliveryCheck.BodiesConform).Findings.Where(finding => finding.Reason == reason).Select(finding => finding.Detail());

    private static CheckReport Check(string operations)
    {
        var contract = RefundProto.File("rpc Echo (RefundRequest) returns (RefundRequest);", fields: Fields);
        return new ParsedDeliveryChecks().Check(new DeliveryCandidate(new DeliveryContent(new ProposedContent(
                new ProposalSubject(ApiIdentity.Of(RefundProto.Service, "v1"), new FileStem("refund-v1")),
                new ProposedFiles([new ProposedFile("examples/refund-v1.examples.yaml",
                    "apiVersion: mocks.microcks.io/v1alpha1\nkind: APIExamples\nmetadata: {name: acme.payments.v1.RefundService, version: v1}\noperations:\n" + operations)]),
                new CoverageReport([])),
            new PullRequestText("foundry: examples", string.Empty)), new SourceContract(contract.Name, contract.Content)));
    }
}
