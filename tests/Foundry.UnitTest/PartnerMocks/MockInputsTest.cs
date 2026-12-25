using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.PartnerMocks;

/// <summary>
/// The print kept beside the mocks (FR-604): the same for two replicas that read the same, another as soon as one input is
/// another, the verified examples included, which the catalogue may write again without a new pass. And the contracts that may
/// stay served while the last one waits.
/// </summary>
public sealed class MockInputsTest
{
    private static readonly DateTimeOffset Read = new(2026, 12, 9, 14, 0, 0, TimeSpan.Zero);
    private static readonly PartnerOpening Opening = new(new ApiName("acme-payments"), new PartnerCompanyId("lumen-bank"));

    [Fact]
    public void Another_input_whichever_it_is_gives_another_print()
    {
        var first = Inputs();
        MockInputs[] others =
        [
            first with { Kept = Kept(Read.AddTicks(1)) },
            first with { Kept = Kept(Read, "nominal") },
            first with { Contracts = "acme-payments 2" },
            first with { Decided = new MockDecisions(PartnerDecisions.Of([Decision(Read.AddTicks(1))]), PartnerMaskDecisions.None) },
            first with { Decided = first.Decided with { Masks = PartnerMaskDecisions.Of([Mask("GET /payments")]) } },
            first with { Decided = first.Decided with { Masks = PartnerMaskDecisions.Of([Mask("GET /refunds")]) } },
            first with { Companies = Companies("Lumen Banking") },
            first with { Opened = [] },
            first with { Teams = ["payments-team", "refunds-team"] },
        ];

        Assert.Equal(first.Print(), Inputs().Print());
        Assert.Equal(others.Length + 1, others.Select(other => other.Print()).Append(first.Print()).Distinct().Count());
    }

    [Fact]
    public void The_contracts_written_since_the_last_decision_may_stay_and_a_newer_decision_leaves_the_present_one_alone()
    {
        var mock = new PartnerMock(Opening.Api, PartnerMockName.Of(Opening.Api, Opening.Company), Files("0"), new PartnerMockDates(Read, Read));
        var renewed = mock.Renewed(Files("1"), Read.AddHours(1));

        Assert.Equal([BlobId.Of("0"), BlobId.Of("1")], renewed.SinceDecision);
        Assert.Equal(new PartnerMockDates(Read.AddHours(1), Read), renewed.Dates);
        Assert.Same(renewed, renewed.DecidedAt(Read));
        Assert.Equal([BlobId.Of("1")], renewed.DecidedAt(Read.AddHours(2)).SinceDecision);
        var often = Enumerable.Range(1, 60).Aggregate(mock, (last, version) => last.Renewed(Files(version.ToString(System.Globalization.CultureInfo.InvariantCulture)), Read));
        Assert.Equal((51, BlobId.Of("10"), BlobId.Of("60")), (often.SinceDecision.Count, often.SinceDecision[0], often.SinceDecision[^1]));
    }

    private static PartnerMockFiles Files(string contract) => new(new ApiVersion("2.3.0"), contract, "examples", new PartnerMockCounts(1, 1));

    private static MockInputs Inputs() => new(Kept(Read), "acme-payments 1", new MockDecisions(PartnerDecisions.Of([Decision(Read)]), PartnerMaskDecisions.None), Companies("Lumen Bank"), [Opening], ["payments-team"]);

    private static InternalCatalogue Kept(DateTimeOffset at, params string[] verified) => InternalCatalogue.Of(
        [
            new CatalogueEntry(new ServedApi(ApiIdentity.Of(Opening.Api.Value, "2.3.0"), ApiProtocol.Rest), new ApiImport(ApiOwner.Of([new TeamSpaceId("payments-team")]), new ImportDate(null)))
                .ExaminedAs(ApiExamples.Of(verified.Select(name => new DeliveredApiExample(new ExampleOfOperation(new OperationKey("GET /payments"), name),
                    new ExampleTrace(new ExampleMaking(new ExampleAnswer("nominal", "200"), new ValueList<string>(["contract"])),
                        new ExampleProof(new ExampleEndorsement(new ExampleReviewer("Lucas", Read), Read), new ExampleReplay(ReplayOutcome.Passed, Read))))))),
        ], at);

    private static PartnerDecision Decision(DateTimeOffset at) => new(new PartnerMove(Opening, PartnerDecisionKind.Opening), new PartnerDecisionTrace(new PartnerDecider("Inès"), at));

    private static PartnerMaskDecision Mask(string operation) => new(
        new PartnerMaskMove(new ApiMask(Opening.Api, new PartnerMask(new MaskedOperation(new OperationKey(operation)), null)), PartnerMaskKind.Masking), new PartnerDecisionTrace(new PartnerDecider("Inès"), Read));

    private static PartnerCompanies Companies(string name) => PartnerCompanies.Of(
        [new PartnerDeclaration(new FederatedCompany(new PartnerCompany(Opening.Company, name), new PartnerFederation(PartnerIssuer.Of("https://sso.lumen-bank.example"), null)), null)]);
}
