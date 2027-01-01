using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Proposal;
using Aggregate = Foundry.Domain.Proposal.Proposal;

namespace Foundry.UnitTest.ProposalAdapters;

/// <summary>The proposals kept in memory (P-I4): found in their own team space only, replaced by identity, safe to share between requests, committed by the unit of work.</summary>
public sealed class InMemoryProposalStoreTests
{
    private static readonly TeamSpaceId Payments = new("payments-team");
    private static readonly TeamSpaceId Claims = new("claims-team");

    private readonly InMemoryProposalStore store = new();

    [Fact]
    public async Task ASavedProposalIsFoundInItsOwnTeamSpaceOnly()
    {
        var proposal = Submitted("proposal-1", Payments);
        await store.SaveAsync(proposal, TestContext.Current.CancellationToken);

        Assert.Same(proposal, await store.FindAsync(new ProposalId("proposal-1"), Payments, TestContext.Current.CancellationToken));
        Assert.Null(await store.FindAsync(new ProposalId("proposal-1"), Claims, TestContext.Current.CancellationToken));
        Assert.Null(await store.FindAsync(new ProposalId("proposal-2"), Payments, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task SavingAgainReplacesTheProposalOfTheSameIdentity()
    {
        var first = Submitted("proposal-1", Payments);
        var again = Submitted("proposal-1", Payments);
        await store.SaveAsync(first, TestContext.Current.CancellationToken);
        await store.SaveAsync(again, TestContext.Current.CancellationToken);

        Assert.Same(again, Assert.Single(await store.AllInAsync(Payments, TestContext.Current.CancellationToken)));
    }

    [Fact]
    public async Task ARemovedProposalLeavesItsTeamSpaceAlone()
    {
        var token = TestContext.Current.CancellationToken;
        await store.SaveAsync(Submitted("proposal-1", Payments), token);
        await store.SaveAsync(Submitted("proposal-2", Payments), token);
        await store.SaveAsync(Submitted("proposal-1", Claims), token);

        await store.RemoveAsync(new ProposalId("proposal-1"), Payments, token);

        Assert.Null(await store.FindAsync(new ProposalId("proposal-1"), Payments, token));
        Assert.Single(await store.AllInAsync(Payments, token));
        Assert.Single(await store.AllInAsync(Claims, token));
    }

    [Fact]
    public async Task TheSameIdInAnotherTeamSpaceIsAnotherProposal()
    {
        await store.SaveAsync(Submitted("proposal-1", Payments), TestContext.Current.CancellationToken);
        await store.SaveAsync(Submitted("proposal-1", Claims), TestContext.Current.CancellationToken);

        Assert.Single(await store.AllInAsync(Payments, TestContext.Current.CancellationToken));
        Assert.Single(await store.AllInAsync(Claims, TestContext.Current.CancellationToken));
        Assert.Empty(await store.AllInAsync(new TeamSpaceId("other-team"), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task TheAsynchronousMembersSaveFindAndListLikeTheSynchronousOnes()
    {
        var token = TestContext.Current.CancellationToken;
        var proposal = Submitted("proposal-1", Payments);

        await store.SaveAsync(proposal, token);

        Assert.Same(proposal, await store.FindAsync(new ProposalId("proposal-1"), Payments, token));
        Assert.Null(await store.FindAsync(new ProposalId("proposal-1"), Claims, token));
        Assert.Same(proposal, Assert.Single(await store.AllInAsync(Payments, token)));
        Assert.Empty(await store.AllInAsync(Claims, token));
    }

    [Fact]
    public async Task TheListOfATeamSpaceIsACopyNoLaterSaveChanges()
    {
        await store.SaveAsync(Submitted("proposal-1", Payments), TestContext.Current.CancellationToken);
        var listed = await store.AllInAsync(Payments, TestContext.Current.CancellationToken);

        await store.SaveAsync(Submitted("proposal-2", Payments), TestContext.Current.CancellationToken);

        Assert.Single(listed);
        Assert.Equal(2, (await store.AllInAsync(Payments, TestContext.Current.CancellationToken)).Count);
    }

    [Fact]
    public async Task CommittingAChangedProposalSavesIt()
    {
        var proposal = Submitted("proposal-1", Payments);
        await store.CommitAsync(proposal, TestContext.Current.CancellationToken);
        proposal.Decide(Key(), Ruling());
        await store.CommitAsync(proposal, TestContext.Current.CancellationToken);

        var found = await store.FindAsync(new ProposalId("proposal-1"), Payments, TestContext.Current.CancellationToken);
        Assert.Same(proposal, found);
        Assert.Equal(0, found!.PendingCount());
        Assert.Single(await store.AllInAsync(Payments, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task ConcurrentSavesNeitherLoseNorDuplicateAProposal()
    {
        await Task.WhenAll(Enumerable.Range(0, 200).Select(number => Task.Run(async () =>
        {
            await store.SaveAsync(Submitted("proposal-" + (number % 50), Payments), TestContext.Current.CancellationToken);
            await store.AllInAsync(Payments, TestContext.Current.CancellationToken);
            await store.FindAsync(new ProposalId("proposal-" + (number % 50)), Payments, TestContext.Current.CancellationToken);
        })));

        Assert.Equal(50, (await store.AllInAsync(Payments, TestContext.Current.CancellationToken)).Count);
    }

    private static ReviewItemKey Key() => new(new OperationKey("GET /pastry"), new ItemName("nominal"));

    private static Ruling Ruling() => new(Verdict.Accepted(), new DecisionStamp(new Reviewer("Claire"), DateTimeOffset.Parse("2026-11-16T10:42:00Z", System.Globalization.CultureInfo.InvariantCulture)));

    private static Aggregate Submitted(string id, TeamSpaceId teamSpace) =>
        Aggregate.Submit(
            new ProposalId(id),
            teamSpace,
            new ProposedContent(
                new ProposalSubject(ApiIdentity.Of("API Pastry", "2.0"), new FileStem("api-pastry-2.0")),
                new ProposedFiles([new ProposedFile("examples/api-pastry-2.0.examples.yaml", "kind: APIExamples")]),
                new CoverageReport([])),
            [ReviewItem.Pending(Key(), new Provenance("nominal"))],
            [],
            []);
}
