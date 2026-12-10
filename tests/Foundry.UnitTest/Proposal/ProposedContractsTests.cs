using System.Globalization;
using Foundry.Application.Proposal;
using Foundry.Application.Shared.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Proposal;
using Foundry.UnitTest.DecisionJournal;
using Foundry.UnitTest.DeliveryPreview;
using static Foundry.Application.Shared.Design.ConsolidatedContractViewModel;

namespace Foundry.UnitTest.Proposal;

/// <summary>
/// What proposed-contracts.feature does not reach (FR-107, E1.13, §11 Isolation): a decision on a proposed contract is final,
/// another team space's proposed contract is an absent one, the same document previewed again proposes nothing new while
/// traffic that changes it proposes a new contract (decision Q2), a document with no operation or that the checks of E1.10
/// block is not proposed, and the team space reads its proposed contracts the most recent first.
/// </summary>
public sealed class ProposedContractsTests
{
    private const string Document = "openapi: 3.1.0\ninfo:\n  title: payment-webhooks\npaths:\n  /webhooks/health:\n    get: {}\n";

    private static readonly TeamSpaceId Payments = new("payments-team");
    private static readonly TeamSpaceId Claims = new("claims-team");
    private static readonly Reviewer Ines = new("Inès");

    private readonly InMemoryProposedContractStore proposedContracts = new();
    private readonly InMemoryDecisionJournal journal = new();
    private readonly FixedDecisionClock clock = new();
    private readonly Consolidations consolidations = new();

    [Theory]
    [InlineData("accept", "accept")]
    [InlineData("accept", "reject")]
    [InlineData("reject", "accept")]
    [InlineData("reject", "reject")]
    public void ADecidedContractRefusesAnyOtherDecisionAndJournalsNothingMore(string first, string second)
    {
        var id = Preview(Document).Proposal!;
        Decide(first, Payments, id);

        Assert.Throws<ProposedContractAlreadyDecidedException>(() => Decide(second, Payments, id));

        Assert.Single(journal.Decisions(Payments));
    }

    [Theory]
    [InlineData("retrieve")]
    [InlineData("accept")]
    [InlineData("reject")]
    public void AnotherTeamSpacesContractIsAnAbsentOne(string action)
    {
        var id = Preview(Document).Proposal!;

        var refused = Assert.Throws<ProposedContractNotFoundException>(() => Decide(action, Claims, id));

        Assert.Equal(new ProposedContractId(id), refused.Id);
        Assert.Empty(journal.Decisions(Claims));
        Assert.Equal(Decision.Pending, Retrieve(Payments, id).State);
    }

    [Fact]
    public void TheSameDocumentPreviewedAgainProposesNothingNewAndChangedTrafficProposesANewContract()
    {
        clock.Set(At("2026-12-09T10:00:00Z"));
        var first = Preview(Document).Proposal!;
        Accept(Payments, first);
        clock.Set(At("2026-12-10T10:00:00Z"));

        var again = Preview(Document).Proposal;
        var changed = Preview(Document + "  /webhooks/settlements:\n    post: {}\n").Proposal!;

        Assert.Equal(first, again);
        var listed = List();
        Assert.Equal([(changed, Decision.Pending, At("2026-12-10T10:00:00Z")), (first, Decision.Accepted, At("2026-12-09T10:00:00Z"))],
            listed.Select(contract => (contract.Id, contract.State, contract.ProposedAt)));
    }

    [Fact]
    public void ADocumentWithoutOperationOrThatTheChecksBlockIsNotProposed()
    {
        var empty = Preview(Document, operations: []);
        var blocked = Preview(Document + "# aws: AKIAIOSFODNN7EXAMPLE\n");

        Assert.Equal((null, null, false), (empty.Proposal, blocked.Proposal, blocked.Checks.Deliverable));
        Assert.Empty(List());
    }

    private TrafficContractPreview Preview(string document, IReadOnlyList<OperationView>? operations = null)
    {
        consolidations.Next = new ConsolidatedContractViewModel("payment-webhooks", [],
            [.. operations ?? [new OperationView("GET", "/webhooks/health", 42, [])]], [], 0, [], document);
        return new PreviewTrafficContractUseCase(consolidations, new ScriptedDeliveryChecks(), proposedContracts, clock)
            .Preview(new PreviewTrafficContractQuery(Payments, "payment-webhooks"));
    }

    private void Decide(string action, TeamSpaceId teamSpace, string id)
    {
        _ = action switch
        {
            "accept" => Accept(teamSpace, id),
            "reject" => new RejectProposedContractUseCase(proposedContracts, journal, clock)
                .Handle(new RejectProposedContractCommand(teamSpace, id, Ines, DecisionReason.None())),
            _ => Retrieve(teamSpace, id),
        };
    }

    private ProposedContractViewModel Accept(TeamSpaceId teamSpace, string id) =>
        new AcceptProposedContractUseCase(proposedContracts, journal, clock).Handle(new AcceptProposedContractCommand(teamSpace, id, Ines));

    private ProposedContractViewModel Retrieve(TeamSpaceId teamSpace, string id) =>
        new RetrieveProposedContractUseCase(proposedContracts).Handle(new RetrieveProposedContractQuery(teamSpace, id));

    private ValueList<ProposedContractSummary> List() =>
        new ListProposedContractsUseCase(proposedContracts).Handle(new ListProposedContractsQuery(Payments)).Contracts;

    private static DateTimeOffset At(string instant) => DateTimeOffset.Parse(instant, CultureInfo.InvariantCulture);

    /// <summary>Test design's consolidation, answering the contract the test sets.</summary>
    private sealed class Consolidations : ITrafficContractConsolidation
    {
        public ConsolidatedContractViewModel? Next { get; set; }

        public ConsolidatedContractViewModel Consolidate(ConsolidateTrafficContractQuery query) => Next!;
    }
}
