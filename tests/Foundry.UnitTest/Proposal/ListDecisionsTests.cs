using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.DecisionJournal;
using Foundry.UnitTest.NominalExamples;

namespace Foundry.UnitTest.Proposal;

/// <summary>The decision history of a team space, the most recent decision first (E1.13, PRD §11 Audit).</summary>
public sealed class ListDecisionsTests
{
    private static readonly TeamSpaceId Team = new("payments-team");
    private static readonly ProposalId Proposal = new("proposal-1");

    [Fact]
    public async Task ListsTheMostRecentDecisionFirst()
    {
        InMemoryDecisionJournal journal = new();
        journal.Record(Team, Decided("Order created", "Claire", "2026-11-16T10:42:00Z"));
        journal.Record(Team, Decided("Order paid", "Karim", "2026-11-16T10:43:00Z"));

        var history = await new ListDecisionsUseCase(journal, new InMemoryProposalRepository(), Contributor.OfTheTeam).HandleAsync(new ListDecisionsQuery(Team, null), TestContext.Current.CancellationToken);

        Assert.Equal(["Order paid", "Order created"], history.Entries.Select(entry => entry.Item.ItemName.Value).ToList());
    }

    private static ProposalItemDecided Decided(string example, string reviewer, string at) =>
        new(new DecidedItem(Proposal, new ReviewItemKey(new OperationKey("POST /orders"), new ItemName(example))),
            new Ruling(Verdict.Accepted(),
                new DecisionStamp(new Reviewer(reviewer), DateTimeOffset.Parse(at, System.Globalization.CultureInfo.InvariantCulture))));
}
