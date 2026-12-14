using System.Globalization;
using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Proposal;
using Foundry.UnitTest.ContractFromTraffic;
using Foundry.UnitTest.DecisionJournal;
using Foundry.UnitTest.DeliveryPreview;
using static Foundry.UnitTest.ContractFromTraffic.OrdersTraffic;

namespace Foundry.UnitTest.Proposal;

/// <summary>
/// What proposed-contracts.feature does not reach (FR-107, E1.13, §11 Isolation): a decision on a proposed contract is final,
/// another team space's proposed contract is an absent one, the same document previewed again proposes nothing new while
/// traffic that changes it proposes a new contract (decision Q2), a document with no operation or that the checks of E1.10
/// block is not proposed, a field is kept by its place, path, presence and types only, and the team space reads its
/// proposed contracts the most recent first. The traffic of payment-webhooks is kept in the in-memory
/// <see cref="OrdersTraffic"/> and consolidated by Test design's real use case (<see cref="TrafficDesign"/>); only the format
/// checks are scripted (<see cref="ScriptedDeliveryChecks"/>).
/// </summary>
public sealed class ProposedContractsTests
{
    private const string Flow = "payment-webhooks";
    private const string Health = "/webhooks/health";
    private const string Settlements = "/webhooks/settlements";

    private static readonly TeamSpaceId Payments = new("payments-team");
    private static readonly TeamSpaceId Claims = new("claims-team");
    private static readonly Reviewer Ines = new("Inès");
    private static readonly Decider InesConfirms = new("Inès");

    private readonly OrdersTraffic traffic = new();
    private readonly TrafficDesign design;
    private readonly ScriptedDeliveryChecks checks = new();
    private readonly InMemoryProposedContractStore proposedContracts = new();
    private readonly InMemoryDecisionJournal journal = new();
    private readonly FixedDecisionClock clock = new();

    public ProposedContractsTests()
    {
        design = new TrafficDesign(traffic);
    }

    [Theory]
    [InlineData("accept", "accept")]
    [InlineData("accept", "reject")]
    [InlineData("reject", "accept")]
    [InlineData("reject", "reject")]
    public void ADecidedContractRefusesAnyOtherDecisionAndJournalsNothingMore(string first, string second)
    {
        var id = ProposeTheHealthCheckContract();
        Act(first, Payments, id);

        Assert.Throws<ProposedContractAlreadyDecidedException>(() => Act(second, Payments, id));

        Assert.Single(journal.Decisions(Payments));
    }

    [Theory]
    [InlineData("retrieve")]
    [InlineData("accept")]
    [InlineData("reject")]
    public void AnotherTeamSpacesContractIsAnAbsentOne(string action)
    {
        var id = ProposeTheHealthCheckContract();

        var refused = Assert.Throws<ProposedContractNotFoundException>(() => Act(action, Claims, id));

        Assert.Equal(new ProposedContractId(id), refused.Id);
        Assert.Empty(journal.Decisions(Claims));
        Assert.Equal(Decision.Pending, Retrieve(Payments, id).State);
    }

    [Fact]
    public void TheSameDocumentPreviewedAgainProposesNothingNewAndChangedTrafficProposesANewContract()
    {
        clock.Set(At("2026-12-09T10:00:00Z"));
        var first = ProposeTheHealthCheckContract();
        Accept(Payments, first);
        clock.Set(At("2026-12-10T10:00:00Z"));

        var again = Preview().Proposal;
        Receive(Call.Post(Settlements, "{\"iban\":\"FR7630006000011234567890189\"}", "{\"status\":\"received\"}"));
        Confirm(Settlements);
        var changed = Preview().Proposal!;

        Assert.Equal(first, again);
        var listed = List();
        Assert.Equal([(changed, Decision.Pending, At("2026-12-10T10:00:00Z")), (first, Decision.Accepted, At("2026-12-09T10:00:00Z"))],
            listed.Select(contract => (contract.Id, contract.State, contract.ProposedAt)));
    }

    [Fact]
    public void ADocumentWithoutOperationOrThatTheChecksBlockIsNotProposed()
    {
        Receive(Call.Get(Health, "{\"status\":\"UP\"}"));
        var unconfirmed = Preview();
        Confirm(Health);
        checks.Finds(DeliveryCheck.OpenapiValid, new CheckFinding(FindingReason.OpenApiInvalid, Flow + ".openapi.yaml", "paths"));
        var blocked = Preview();

        Assert.Equal((true, null, null, false), (unconfirmed.Contract.Empty, unconfirmed.Proposal, blocked.Proposal, blocked.Checks.Deliverable));
        Assert.Empty(List());
    }

    [Fact]
    public void AProposedContractDescribesEachFieldByItsPlacePathPresenceAndTypesOnly()
    {
        Receive(Call.Post(Settlements, "{\"iban\":\"FR7630006000011234567890189\",\"merchantName\":\"Boulangerie Martin\"}", "{\"status\":\"received\"}"));
        Receive(Call.Post(Settlements, "{\"iban\":\"FR7630006000011234567890189\"}", "{\"status\":\"received\"}"));
        Confirm(Settlements);

        var read = Retrieve(Payments, Preview().Proposal!);

        var operation = Assert.Single(read.Operations);
        Assert.Equal(("POST", Settlements, 2), (operation.Method, operation.Path, operation.Calls));
        Assert.Equal(
            [
                new ProposedFieldView("request", "iban", true, ["string"]),
                new ProposedFieldView("request", "merchantName", false, ["string"]),
                new ProposedFieldView("response 201", "status", true, ["string"]),
            ],
            operation.Fields);
    }

    /// <summary>The health checks of payment-webhooks received, their path confirmed and previewed: the id of the contract proposed.</summary>
    private string ProposeTheHealthCheckContract()
    {
        Receive(Call.Get(Health, "{\"status\":\"UP\"}"));
        Confirm(Health);
        return Preview().Proposal!;
    }

    private void Receive(Call call) => traffic.Export(Payments, Flow, [call]);

    private void Confirm(string path) => design.Confirm.Handle(new ConfirmPathPatternCommand(Payments, new PathPatternId(path), InesConfirms));

    private TrafficContractPreview Preview() =>
        new PreviewTrafficContractUseCase(design.Consolidate, checks, proposedContracts, clock).Preview(new PreviewTrafficContractQuery(Payments, Flow));

    /// <summary>Retrieves, accepts or rejects the contract of that id in that team space.</summary>
    private void Act(string action, TeamSpaceId teamSpace, string id)
    {
        switch (action)
        {
            case "accept":
                Accept(teamSpace, id);
                break;
            case "reject":
                new RejectProposedContractUseCase(proposedContracts, journal, clock)
                    .Handle(new RejectProposedContractCommand(teamSpace, new ProposedContractId(id), Ines, DecisionReason.None()));
                break;
            default:
                Retrieve(teamSpace, id);
                break;
        }
    }

    private void Accept(TeamSpaceId teamSpace, string id) =>
        new AcceptProposedContractUseCase(proposedContracts, journal, clock)
            .Handle(new AcceptProposedContractCommand(teamSpace, new ProposedContractId(id), Ines));

    private ProposedContractViewModel Retrieve(TeamSpaceId teamSpace, string id) =>
        new RetrieveProposedContractUseCase(proposedContracts).Handle(new RetrieveProposedContractQuery(teamSpace, id));

    private ValueList<ProposedContractSummary> List() =>
        new ListProposedContractsUseCase(proposedContracts).Handle(new ListProposedContractsQuery(Payments)).Contracts;

    private static DateTimeOffset At(string instant) => DateTimeOffset.Parse(instant, CultureInfo.InvariantCulture);
}
