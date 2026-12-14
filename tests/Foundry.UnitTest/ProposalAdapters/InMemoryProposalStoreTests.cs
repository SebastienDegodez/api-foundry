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
    public void ASavedProposalIsFoundInItsOwnTeamSpaceOnly()
    {
        var proposal = Submitted("proposal-1", Payments);
        store.Save(proposal);

        Assert.Same(proposal, store.Find(new ProposalId("proposal-1"), Payments));
        Assert.Null(store.Find(new ProposalId("proposal-1"), Claims));
        Assert.Null(store.Find(new ProposalId("proposal-2"), Payments));
    }

    [Fact]
    public void SavingAgainReplacesTheProposalOfTheSameIdentity()
    {
        var first = Submitted("proposal-1", Payments);
        var again = Submitted("proposal-1", Payments);
        store.Save(first);
        store.Save(again);

        Assert.Same(again, Assert.Single(store.AllIn(Payments)));
    }

    [Fact]
    public void TheSameIdInAnotherTeamSpaceIsAnotherProposal()
    {
        store.Save(Submitted("proposal-1", Payments));
        store.Save(Submitted("proposal-1", Claims));

        Assert.Single(store.AllIn(Payments));
        Assert.Single(store.AllIn(Claims));
        Assert.Empty(store.AllIn(new TeamSpaceId("other-team")));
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
    public void TheListOfATeamSpaceIsACopyNoLaterSaveChanges()
    {
        store.Save(Submitted("proposal-1", Payments));
        var listed = store.AllIn(Payments);

        store.Save(Submitted("proposal-2", Payments));

        Assert.Single(listed);
        Assert.Equal(2, store.AllIn(Payments).Count);
    }

    [Fact]
    public void CommittingAChangedProposalSavesIt()
    {
        var proposal = Submitted("proposal-1", Payments);
        store.Commit(proposal);
        proposal.Decide(Key(), Ruling());
        store.Commit(proposal);

        var found = store.Find(new ProposalId("proposal-1"), Payments);
        Assert.Same(proposal, found);
        Assert.Equal(0, found!.PendingCount());
        Assert.Single(store.AllIn(Payments));
    }

    [Fact]
    public async Task ConcurrentSavesNeitherLoseNorDuplicateAProposal()
    {
        await Task.WhenAll(Enumerable.Range(0, 200).Select(number => Task.Run(() =>
        {
            store.Save(Submitted("proposal-" + (number % 50), Payments));
            store.AllIn(Payments);
            store.Find(new ProposalId("proposal-" + (number % 50)), Payments);
        })));

        Assert.Equal(50, store.AllIn(Payments).Count);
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
