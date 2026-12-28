using System.Globalization;
using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.DeliveredExamples;

namespace Foundry.UnitTest.Proposal;

/// <summary>
/// What delivered-examples.feature and delivered-examples-in-microcks.feature do not reach (FR-104, NFR-03): the team
/// space reads its journal the most recent opening first, whatever the order the openings were kept in; before any reading
/// of Microcks, nothing is told of Microcks and nothing is stale; an entry opened after the last reading tells nothing of
/// Microcks until the next one; a reading is stale only beyond the threshold, strictly.
/// </summary>
public sealed class ListDeliveredExamplesTests
{
    private static readonly TeamSpaceId Payments = new("payments-team");

    private static readonly DateTimeOffset ReadAt = new(2027, 1, 7, 8, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan Threshold = TimeSpan.FromDays(7);

    private readonly InMemoryDeliveredExamplesJournal journal = new();
    private readonly InMemoryMicrocksReadings readings = new();

    [Fact]
    public async Task TheMostRecentOpeningComesFirst()
    {
        Open("482", "2026-12-10T09:00:00Z");
        Open("497", "2026-12-15T09:00:00Z");
        Open("488", "2026-12-11T09:00:00Z");

        var read = await new ListDeliveredExamplesUseCase(journal, new InMemoryMicrocksReadings(), TimeSpan.FromDays(7), TimeProvider.System, Contributor.OfTheTeam).HandleAsync(new ListDeliveredExamplesQuery(Payments), TestContext.Current.CancellationToken);

        Assert.Equal(["497", "488", "482"], read.Entries.Select(entry => entry.PullRequest.Number));
    }

    [Fact]
    public async Task BeforeAnyReadingOfMicrocksNothingIsToldOfMicrocksAndNothingIsStale()
    {
        Open("482", "2026-12-10T09:00:00Z");

        var read = await ListAt(ReadAt.AddDays(30));

        Assert.Null(read.MicrocksReadAt);
        Assert.False(read.Stale);
        Assert.Null(Assert.Single(read.Entries).Microcks);
    }

    [Fact]
    public async Task AnEntryTheLastReadingDoesNotHoldYetTellsNothingOfMicrocks()
    {
        readings.Write(Payments, new MicrocksReading(ReadAt, []));
        Open("497", "2027-01-07T09:00:00Z");

        Assert.Null(Assert.Single((await ListAt(ReadAt.AddHours(2))).Entries).Microcks);
    }

    [Fact]
    public async Task AReadingAsOldAsTheThresholdIsNotStale()
    {
        readings.Write(Payments, new MicrocksReading(ReadAt, []));

        var read = await ListAt(ReadAt + Threshold);

        Assert.Equal(ReadAt, read.MicrocksReadAt);
        Assert.False(read.Stale);
    }

    [Fact]
    public async Task AReadingOlderThanTheThresholdIsStale()
    {
        readings.Write(Payments, new MicrocksReading(ReadAt, []));

        Assert.True((await ListAt(ReadAt + Threshold + TimeSpan.FromTicks(1))).Stale);
    }

    private async Task<DeliveredExamplesViewModel> ListAt(DateTimeOffset now) =>
        await new ListDeliveredExamplesUseCase(journal, readings, Threshold, new FixedTime(now), Contributor.OfTheTeam).HandleAsync(new ListDeliveredExamplesQuery(Payments), TestContext.Current.CancellationToken);

    private sealed class FixedTime(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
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
