using System.Globalization;
using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.UnitTest.DeliveredExamples;

namespace Foundry.UnitTest.Proposal;

/// <summary>
/// What delivered-examples.feature does not reach (FR-104): the team space reads its journal the most recent opening
/// first, whatever the order the openings were kept in.
/// </summary>
public sealed class ListDeliveredExamplesTests
{
    private static readonly TeamSpaceId Payments = new("payments-team");

    private readonly InMemoryDeliveredExamplesJournal journal = new();

    [Fact]
    public void TheMostRecentOpeningComesFirst()
    {
        Open("482", "2026-12-10T09:00:00Z");
        Open("497", "2026-12-15T09:00:00Z");
        Open("488", "2026-12-11T09:00:00Z");

        var read = new ListDeliveredExamplesUseCase(journal, new InMemoryMicrocksReadings(), TimeSpan.FromDays(7), TimeProvider.System).Handle(new ListDeliveredExamplesQuery(Payments));

        Assert.Equal(["497", "488", "482"], read.Entries.Select(entry => entry.PullRequest.Number));
    }

    private void Open(string number, string at) => journal.Record(Payments, new ExamplePullRequestOpened(
        new DeliveredExample(
            new ExampleSubject(ApiIdentity.Of("acme-payments", "2.3.0"),
                new ReviewItemKey(new OperationKey("refunds.create"), new ItemName("remboursement-partiel-25-eur"))),
            new ExampleReview(new ExampleProduction("boundary-values", new ValueOrigins([])), new Reviewer("Claire"))),
        new PullRequestOpening(new PullRequestLocation(
            new PullRequestBranches(RepositoryBranch.Of(Forge.GitHub, "paiements/acme-payments", "main"),
                new BranchName("foundry/acme-payments-" + number)),
            new Uri("https://github.com/paiements/acme-payments/pull/" + number), new PullRequestPin(number, DeliveredExamplesForge.Pushed)),
            DateTimeOffset.Parse(at, CultureInfo.InvariantCulture))));
}
