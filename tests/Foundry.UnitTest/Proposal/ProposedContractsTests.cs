using Foundry.UnitTest.Authorization;
using System.Globalization;
using Foundry.Application.Design;
using Foundry.Application.Shared;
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
    public async Task ADecidedContractRefusesAnyOtherDecisionAndJournalsNothingMore(string first, string second)
    {
        var id = await ProposeTheHealthCheckContract();
        await Act(first, Payments, id);

        await Assert.ThrowsAsync<ProposedContractAlreadyDecidedException>(() => Act(second, Payments, id));

        Assert.Single(journal.Decisions(Payments));
    }

    [Theory]
    [InlineData("retrieve")]
    [InlineData("accept")]
    [InlineData("reject")]
    public async Task AnotherTeamSpacesContractIsAnAbsentOne(string action)
    {
        var id = await ProposeTheHealthCheckContract();

        var refused = await Assert.ThrowsAsync<ProposedContractNotFoundException>(() => Act(action, Claims, id));

        Assert.Equal(new ProposedContractId(id), refused.Id);
        Assert.Empty(journal.Decisions(Claims));
        Assert.Equal(Decision.Pending, (await Retrieve(Payments, id)).State);
    }

    [Fact]
    public async Task TheSameDocumentPreviewedAgainProposesNothingNewAndChangedTrafficProposesANewContract()
    {
        clock.Set(At("2026-12-09T10:00:00Z"));
        var first = await ProposeTheHealthCheckContract();
        await Accept(Payments, first);
        clock.Set(At("2026-12-10T10:00:00Z"));

        var again = (await Preview()).Proposal;
        Receive(Call.Post(Settlements, "{\"iban\":\"FR7630006000011234567890189\"}", "{\"status\":\"received\"}"));
        await Confirm(Settlements);
        var changed = (await Preview()).Proposal!;

        Assert.Equal(first, again);
        var listed = await List();
        Assert.Equal([(changed, Decision.Pending, At("2026-12-10T10:00:00Z")), (first, Decision.Accepted, At("2026-12-09T10:00:00Z"))],
            listed.Select(contract => (contract.Id, contract.State, contract.ProposedAt)));
    }

    [Fact]
    public async Task ThePreviewIsReadByAMemberOfTheTeamSpaceOnlyAndProposesNothingForAnother()
    {
        Receive(Call.Get(Health, "{\"status\":\"UP\"}"));
        await Confirm(Health);

        await Assert.ThrowsAsync<NotATeamSpaceMemberException>(async () => await PreviewFor(SignedInUser.MemberOf(Claims.Value)));

        Assert.Empty(await List());
    }

    [Fact]
    public async Task ADocumentWithoutOperationOrThatTheChecksBlockIsNotProposed()
    {
        Receive(Call.Get(Health, "{\"status\":\"UP\"}"));
        var unconfirmed = await Preview();
        await Confirm(Health);
        checks.Finds(DeliveryCheck.OpenapiValid, new CheckFinding(FindingReason.OpenApiInvalid, Flow + ".openapi.yaml", "paths"));
        var blocked = await Preview();

        Assert.Equal((true, null, null, false), (unconfirmed.Contract.Empty, unconfirmed.Proposal, blocked.Proposal, blocked.Checks.Deliverable));
        Assert.Empty(await List());
    }

    [Fact]
    public async Task AProposedContractDescribesEachFieldByItsPlacePathPresenceAndTypesOnly()
    {
        Receive(Call.Post(Settlements, "{\"iban\":\"FR7630006000011234567890189\",\"merchantName\":\"Boulangerie Martin\"}", "{\"status\":\"received\"}"));
        Receive(Call.Post(Settlements, "{\"iban\":\"FR7630006000011234567890189\"}", "{\"status\":\"received\"}"));
        await Confirm(Settlements);

        var read = await Retrieve(Payments, (await Preview()).Proposal!);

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
    private async Task<string> ProposeTheHealthCheckContract()
    {
        Receive(Call.Get(Health, "{\"status\":\"UP\"}"));
        await Confirm(Health);
        return (await Preview()).Proposal!;
    }

    private void Receive(Call call) => traffic.Export(Payments, Flow, [call]);

    private async Task Confirm(string path) => await design.Confirm.HandleAsync(new ConfirmPathPatternCommand(Payments, new PathPatternId(path), InesConfirms), TestContext.Current.CancellationToken);

    private ValueTask<TrafficContractPreview> Preview() => PreviewFor(SignedInUser.ReaderOf(Payments.Value));

    private ValueTask<TrafficContractPreview> PreviewFor(SignedInUser user) =>
        new PreviewTrafficContractUseCase(design.Consolidate, checks, proposedContracts, clock, user).PreviewAsync(new PreviewTrafficContractQuery(Payments, Flow), TestContext.Current.CancellationToken);

    /// <summary>Retrieves, accepts or rejects the contract of that id in that team space.</summary>
    private async Task Act(string action, TeamSpaceId teamSpace, string id)
    {
        switch (action)
        {
            case "accept":
                await Accept(teamSpace, id);
                break;
            case "reject":
                await new RejectProposedContractUseCase(proposedContracts, journal, clock, Contributor.OfTheTeam)
                    .HandleAsync(new RejectProposedContractCommand(teamSpace, new ProposedContractId(id), Ines, DecisionReason.None()), TestContext.Current.CancellationToken);
                break;
            default:
                await Retrieve(teamSpace, id);
                break;
        }
    }

    private async Task Accept(TeamSpaceId teamSpace, string id) =>
        await new AcceptProposedContractUseCase(proposedContracts, journal, clock, Contributor.OfTheTeam)
            .HandleAsync(new AcceptProposedContractCommand(teamSpace, new ProposedContractId(id), Ines), TestContext.Current.CancellationToken);

    private async Task<ProposedContractViewModel> Retrieve(TeamSpaceId teamSpace, string id) =>
        await new RetrieveProposedContractUseCase(proposedContracts, Contributor.OfTheTeam).HandleAsync(new RetrieveProposedContractQuery(teamSpace, id), TestContext.Current.CancellationToken);

    private async Task<ValueList<ProposedContractSummary>> List() =>
        (await new ListProposedContractsUseCase(proposedContracts, Contributor.OfTheTeam).HandleAsync(new ListProposedContractsQuery(Payments), TestContext.Current.CancellationToken)).Contracts;

    private static DateTimeOffset At(string instant) => DateTimeOffset.Parse(instant, CultureInfo.InvariantCulture);
}
