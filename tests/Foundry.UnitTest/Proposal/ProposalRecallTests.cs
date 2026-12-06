namespace Foundry.UnitTest.Proposal;

using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Aggregate = Foundry.Domain.Proposal.Proposal;

/// <summary>Port of ProposalRecallTest.java.</summary>
public sealed class ProposalRecallTests
{
    private static readonly ProposalId ProposalIdentifier = new("proposal-1");
    private static readonly TeamSpaceId TeamSpace = new("payments-team");
    private static readonly ReviewItemKey ReadPastry = Key("GET /pastry/{name}");
    private static readonly ReviewItemKey ListPastries = Key("GET /pastry");

    private static readonly ProposedContent Content = new(
        new ProposalSubject(ApiIdentity.Of("API Pastry", "2.0"), new FileStem("api-pastry-2.0")),
        new ProposedFiles([new ProposedFile("examples/api-pastry-2.0.examples.yaml", "kind: APIExamples")]),
        new CoverageReport([]));

    private static readonly Checks AllPassed = new(candidate => candidate.Report(
    [
        CheckResult.Passed(DeliveryCheck.OpenapiValid), CheckResult.Passed(DeliveryCheck.ApiExamplesValid),
        CheckResult.Passed(DeliveryCheck.OperationKeysConform), CheckResult.Passed(DeliveryCheck.ArazzoValid),
    ]));

    private static readonly Writer PullRequestWriter = new(proposal => new PullRequestText("generated", "body"));
    private static readonly Filter KeepFiles = new((files, rejected) => files);

    private static readonly Ruling ByClaire = new(Verdict.Accepted(),
        new DecisionStamp(new Reviewer("Claire"), DateTimeOffset.Parse("2026-11-16T10:42:00Z", System.Globalization.CultureInfo.InvariantCulture)));

    [Fact]
    public void AnApprovedProposalComesBackWithItsSnapshotAndRefusesNewDecisions()
    {
        Aggregate proposal = Submitted();
        proposal.Decide(ReadPastry, ByClaire);
        proposal.Decide(ListPastries, ByClaire);
        proposal.EditPullRequestDescription(new PullRequestText("foundry: examples", "reviewed"));
        proposal.Approve(KeepFiles, PullRequestWriter, AllPassed);
        Aggregate recalled = Recalled(proposal);
        Assert.Equal(RecordOf(proposal), RecordOf(recalled));
        Assert.Equal(proposal.ApprovedSnapshot(), recalled.ApprovedSnapshot());
        Assert.Throws<ProposalAlreadyApprovedException>(() => recalled.Decide(ReadPastry, ByClaire));
    }

    [Fact]
    public void AProposalUnderReviewComesBackWithItsDecisionsAndCanStillBeDecided()
    {
        Aggregate proposal = Submitted();
        proposal.Decide(ReadPastry, ByClaire);
        Aggregate recalled = Recalled(proposal);
        Assert.Equal(RecordOf(proposal), RecordOf(recalled));
        Assert.Equal(1, recalled.PendingCount());
        recalled.Decide(ListPastries, ByClaire);
        Assert.Equal(0, recalled.PendingCount());
        Assert.Equal(1, proposal.PendingCount());
    }

    [Fact]
    public void AProposalComesBackWithItsEditedDescriptionItsNotesAndItsNotices()
    {
        Aggregate proposal = Submitted();
        proposal.EditPullRequestDescription(new PullRequestText("foundry: examples", "reviewed"));
        Recorded recorded = new();
        Recalled(proposal).RecordTo(recorded);
        Assert.Contains(new PullRequestText("foundry: examples", "reviewed"), recorded.Told);
        Assert.Equal([new ProposalNote("ContractUnreadable", ["api-pastry-2.0.yaml"])],
            recorded.Told.OfType<IReadOnlyList<ProposalNote>>().Single());
        Assert.Equal([new Notice(new OperationKey("DELETE /pastry/{name}"), "NoExample")],
            recorded.Told.OfType<IReadOnlyList<Notice>>().Single());
    }

    [Fact]
    public void ARecallWithoutIdentityOrDeliveryIsRefused()
    {
        ProposalRecall withoutIdentity = new();
        withoutIdentity.Delivery(new ProposedDelivery(Content, null));
        ProposalRecall withoutDelivery = new();
        withoutDelivery.Identity(ProposalIdentifier, TeamSpace);
        Assert.Throws<InvalidOperationException>(withoutIdentity.Proposal);
        Assert.Throws<InvalidOperationException>(withoutDelivery.Proposal);
    }

    private static Aggregate Submitted() =>
        Aggregate.Submit(ProposalIdentifier, TeamSpace,
            new ProposedDelivery(Content, new SourceContract("api-pastry-2.0.yaml", "openapi: 3.0.3")),
            [ReviewItem.Pending(ReadPastry, new Provenance("nominal")),
                ReviewItem.Pending(ListPastries, new Provenance("nominal"), Severity.Breaking)],
            [new Notice(new OperationKey("DELETE /pastry/{name}"), "NoExample")],
            [new ProposalNote("ContractUnreadable", ["api-pastry-2.0.yaml"])]);

    private static Aggregate Recalled(Aggregate proposal)
    {
        ProposalRecall recall = new();
        proposal.RecordTo(recall);
        return recall.Proposal();
    }

    private static List<object> RecordOf(Aggregate proposal)
    {
        Recorded recorded = new();
        proposal.RecordTo(recorded);
        return recorded.Told;
    }

    private static ReviewItemKey Key(string operation) => new(new OperationKey(operation), new ItemName("nominal"));

    private sealed class Recorded : IProposalRecording
    {
        public List<object> Told { get; } = [];

        public void Identity(ProposalId id, TeamSpaceId teamSpaceId) => Told.Add((id, teamSpaceId));

        public void Delivery(ProposedDelivery proposed) => Told.Add(proposed);

        public void Edited(PullRequestText text) => Told.Add(text);

        public void Approved(DeliveryContent content) => Told.Add(content);

        public void Item(ReviewItemKey key, Provenance provenance, Severity severity, Decision decision) =>
            Told.Add((key, provenance, severity, decision));

        public void Notes(IReadOnlyList<ProposalNote> notes) => Told.Add(notes);

        public void Notices(IReadOnlyList<Notice> notices) => Told.Add(notices);
    }
}
