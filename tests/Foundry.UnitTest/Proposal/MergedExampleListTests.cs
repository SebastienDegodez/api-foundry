using System.Globalization;
using Foundry.Application.Proposal;
using Foundry.Application.Proposal.Published;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.UnitTest.DeliveredExamples;

namespace Foundry.UnitTest.Proposal;

/// <summary>
/// What catalogue-reviewed-examples.feature does not reach (FR-102, FR-104): an example delivered again, by a later merged
/// pull request of another team space, reads as that one delivered it; the merge instant decides, never the order the
/// journal kept the lines in; a pull request still open, or closed without a merge, delivers nothing; the read model gives
/// the reviewer and the instant of the review only for an example a person accepted, the status of its response and the
/// kinds of origin of its values. Its last test in Microcks comes from the last reading kept for the team space whose merged
/// delivery wins (EP-001-S13), joined by API version, operation and example name; none when that reading does not hold one.
/// </summary>
public sealed class MergedExampleListTests
{
    private static readonly TeamSpaceId Payments = new("payments-team");
    private static readonly TeamSpaceId Claims = new("claims-team");
    private static readonly DateTimeOffset ReviewedAt = At("2026-12-08T09:12:00Z");

    private readonly InMemoryDeliveredExamplesJournal journal = new();
    private readonly InMemoryMicrocksReadings readings = new();

    [Fact]
    public async Task AnExampleDeliveredAgainByALaterMergeOfAnotherTeamSpaceReadsAsThatOneDeliveredIt()
    {
        Deliver(Claims, ("52", "remboursement-total", Person("Hugo")), (PullRequestState.Merged, "2026-12-11T10:00:00Z"));
        Deliver(Payments, ("47", "remboursement-total", Person("Inès Garnier")), (PullRequestState.Merged, "2026-12-08T16:30:00Z"));

        var merged = Assert.Single(await List());

        Assert.Equal(("Hugo", At("2026-12-11T10:00:00Z")), (merged.ReviewedBy, merged.MergedAt));
        Assert.False(merged.DeliveredOnce);
    }

    [Fact]
    public async Task AnExampleOneMergedPullRequestDeliveredIsDeliveredOnceWhateverTheOthersAndThoseThatDidNotMerge()
    {
        Deliver(Payments, ("47", "remboursement-total", Person("Inès Garnier")), (PullRequestState.Merged, "2026-12-08T16:30:00Z"));
        Deliver(Payments, ("48", "remboursement-total", Person("Inès Garnier")), null);
        Deliver(Claims, ("52", "remboursement-partiel", Person("Hugo")), (PullRequestState.Merged, "2026-12-11T10:00:00Z"));

        Assert.All(await List(), merged => Assert.True(merged.DeliveredOnce));
    }

    [Fact]
    public async Task APullRequestStillOpenOrClosedWithoutAMergeDeliversNothing()
    {
        Deliver(Payments, ("49", "remboursement-en-devise", Person("Inès Garnier")), null);
        Deliver(Payments, ("46", "remboursement-annule", Person("Inès Garnier")), (PullRequestState.Closed, "2026-12-09T10:00:00Z"));
        Deliver(Payments, ("47", "remboursement-total", Person("Inès Garnier")), (PullRequestState.Merged, "2026-12-08T16:30:00Z"));

        Assert.Equal(["remboursement-total"], (await List()).Select(merged => merged.Example));
    }

    [Fact]
    public async Task AnExampleAPersonAcceptedTellsWhoAndWhenWithTheStatusAndTheOriginsOfItsValues()
    {
        Deliver(Payments, ("47", "montant-superieur-au-paiement", Person("Inès Garnier")), (PullRequestState.Merged, "2026-12-08T16:30:00Z"));

        var merged = Assert.Single(await List());

        Assert.Equal(
            (ApiIdentity.Of("acme-payments", "2.3.0"), "refunds.create", "declared-error", "422", "Inès Garnier", (DateTimeOffset?)ReviewedAt),
            (merged.Api, merged.Operation, merged.Technique, merged.Status, merged.ReviewedBy, merged.ReviewedAt));
        Assert.Equal(["technique", "dictionary"], merged.Origins);
    }

    [Fact]
    public async Task AnExampleTheTeamRuleAcceptedTellsNoReviewerAndNoInstant()
    {
        Deliver(Payments, ("48", "remboursement-partiel", ExampleAcceptance.TeamRule), (PullRequestState.Merged, "2026-12-10T09:00:00Z"));

        var merged = Assert.Single(await List());

        Assert.Equal((null, null), (merged.ReviewedBy, merged.ReviewedAt));
    }

    [Fact]
    public async Task AnExampleDeliveredAgainByAnotherTeamSpaceReadsItsLastTestInTheReadingOfThatTeamSpace()
    {
        Deliver(Claims, ("52", "remboursement-total", Person("Hugo")), (PullRequestState.Merged, "2026-12-11T10:00:00Z"));
        Deliver(Payments, ("47", "remboursement-total", Person("Inès Garnier")), (PullRequestState.Merged, "2026-12-08T16:30:00Z"));
        Read(Payments, new LastTest(TestOutcome.Passed, At("2026-12-12T06:10:00Z")));
        Read(Claims, new LastTest(TestOutcome.Failed, At("2026-12-12T06:20:00Z")));

        var merged = Assert.Single(await List());

        Assert.Equal(new LastTestFact("failed", At("2026-12-12T06:20:00Z")), merged.LastTest);
    }

    [Fact]
    public async Task AnExampleTheReadingOfItsTeamSpaceDoesNotTestReadsNoLastTest()
    {
        Deliver(Payments, ("47", "remboursement-total", Person("Inès Garnier")), (PullRequestState.Merged, "2026-12-08T16:30:00Z"));
        Deliver(Claims, ("52", "remboursement-partiel", Person("Hugo")), (PullRequestState.Merged, "2026-12-11T10:00:00Z"));
        Read(Payments, null);

        Assert.Equal([null, null], (await List()).Select(merged => merged.LastTest));
    }

    private void Read(TeamSpaceId team, LastTest? lastTest) => readings.Write(team, new MicrocksReading(At("2026-12-12T07:00:00Z"),
        [new ExampleReading(new ExampleSubject(ApiIdentity.Of("acme-payments", "2.3.0"), new ReviewItemKey(new OperationKey("refunds.create"), new ItemName("remboursement-total"))),
            ExampleInMicrocks.ImportedWith(lastTest))]));

    private static ExampleAcceptance Person(string name) => new(new Reviewer(name), ReviewedAt);

    private static DateTimeOffset At(string text) => DateTimeOffset.Parse(text, CultureInfo.InvariantCulture);

    private async Task<IReadOnlyList<MergedExampleFact>> List() => (await new MergedExampleList(journal, readings).MergedAsync(TestContext.Current.CancellationToken)).Examples;

    private void Deliver(TeamSpaceId team, (string Number, string Example, ExampleAcceptance Acceptance) opened, (PullRequestState State, string At)? settled)
    {
        var address = new Uri("https://github.com/acme/payments-api/pull/" + opened.Number);
        journal.Record(team, new ExamplePullRequestOpened(
            new DeliveredExample(
                new ExampleSubject(ApiIdentity.Of("acme-payments", "2.3.0"),
                    new ReviewItemKey(new OperationKey("refunds.create"), new ItemName(opened.Example))),
                new ExampleReview(
                    new ExampleProduction(new ExampleDesign("declared-error", "422"), new ValueOrigins([OriginKind.Technique, OriginKind.Dictionary])),
                    opened.Acceptance)),
            new PullRequestOpening(new PullRequestLocation(
                new PullRequestBranches(RepositoryBranch.Of(Forge.GitHub, "acme/payments-api", "main"),
                    new BranchName("foundry/acme-payments-" + opened.Number)),
                address, new PullRequestPin(opened.Number, DeliveredExamplesForge.Pushed)),
                At("2026-12-07T09:00:00Z"))));
        if (settled is { } settlement)
        {
            journal.Settle(team, new PullRequestSettled(new PullRequestAddress(address.OriginalString), new PullRequestSettlement(settlement.State, At(settlement.At))));
        }
    }
}
