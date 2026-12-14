using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Infrastructure.Design;

namespace Foundry.UnitTest.Design;

/// <summary>The answers held for a proposal between the command that fills the gaps and the generation that reads them: bounded by size and by age, read without change.</summary>
public sealed class ProposalGapAnswersTests
{
    private readonly Clock clock = new();

    [Fact]
    public async Task AnswersKeptForAProposalAreReadForThatProposalOnly()
    {
        var store = new ProposalGapAnswers(clock);
        var mine = Answers();
        await store.KeepAsync(new ProposalId("mine"), mine, TestContext.Current.CancellationToken);

        Assert.Same(mine, await store.OfAsync(new ProposalId("mine"), TestContext.Current.CancellationToken));
        Assert.Empty(await store.OfAsync(new ProposalId("other"), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task AReadChangesNothing()
    {
        var store = new ProposalGapAnswers(clock);
        var mine = Answers();
        await store.KeepAsync(new ProposalId("mine"), mine, TestContext.Current.CancellationToken);

        await store.OfAsync(new ProposalId("mine"), TestContext.Current.CancellationToken);

        Assert.Same(mine, await store.OfAsync(new ProposalId("mine"), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task TheOldestProposalLeavesOnceTheStoreIsFull()
    {
        var store = new ProposalGapAnswers(clock, capacity: 2);
        foreach (var id in new[] { "first", "second", "third" })
        {
            await store.KeepAsync(new ProposalId(id), Answers(), TestContext.Current.CancellationToken);
        }

        Assert.Empty(await store.OfAsync(new ProposalId("first"), TestContext.Current.CancellationToken));
        Assert.NotEmpty(await store.OfAsync(new ProposalId("second"), TestContext.Current.CancellationToken));
        Assert.NotEmpty(await store.OfAsync(new ProposalId("third"), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task AProposalOlderThanTheTimeToLiveIsNoLongerReadAndLeavesWithTheNextKeep()
    {
        var store = new ProposalGapAnswers(clock, timeToLive: TimeSpan.FromMinutes(5));
        await store.KeepAsync(new ProposalId("old"), Answers(), TestContext.Current.CancellationToken);

        clock.Advance(TimeSpan.FromMinutes(5));

        Assert.Empty(await store.OfAsync(new ProposalId("old"), TestContext.Current.CancellationToken));
        await store.KeepAsync(new ProposalId("new"), Answers(), TestContext.Current.CancellationToken);
        Assert.NotEmpty(await store.OfAsync(new ProposalId("new"), TestContext.Current.CancellationToken));
        Assert.Equal(1, store.Count);
    }

    private static IReadOnlyList<AnsweredGap> Answers() => [new AnsweredGap(null!, null)];

    private sealed class Clock : TimeProvider
    {
        private DateTimeOffset now = new(2026, 12, 14, 10, 0, 0, TimeSpan.Zero);

        internal void Advance(TimeSpan by) => now += by;

        public override DateTimeOffset GetUtcNow() => now;
    }
}
