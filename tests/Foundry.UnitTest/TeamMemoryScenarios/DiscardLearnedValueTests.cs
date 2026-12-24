using Foundry.UnitTest.Authorization;
using Foundry.Application.TeamSpace;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.UnitTest.TeamMemoryScenarios;

/// <summary>Only a value the team space's memory proposes is discarded (E4.2): a valid value it does not propose is refused, nothing appended.</summary>
public sealed class DiscardLearnedValueTests
{
    private static readonly TeamSpaceId Team = new("payments-team");

    [Fact]
    public async Task AValueTheMemoryDoesNotProposeIsRefusedAndNothingIsAppended()
    {
        RecordedMemoryJournal journal = new();
        LearnedValue customer = LearnedValue.Named("customer.id", "CUS-20931")!;
        journal.Record(Team, MemoryEntry.Confirmed(customer, "p1"), "claire");
        journal.Record(Team, MemoryEntry.Confirmed(customer, "p2"), "claire");

        await Assert.ThrowsAsync<LearnedValueNotFoundException>(() => new DiscardLearnedValueUseCase(journal, new MemoryTeamFolder(), Contributor.OfTheTeam)
            .HandleAsync(new DiscardLearnedValueCommand(Team, "customer.id", "CUS-20931", "claire"), TestContext.Current.CancellationToken));
        Assert.Equal(2, journal.Memory(Team).Entries.Count);
    }
}
