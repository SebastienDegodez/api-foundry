using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.UnitTest.TeamFolderEditing;
using Foundry.UnitTest.TeamMemoryScenarios;

namespace Foundry.UnitTest.TrafficDictionaryValues;

/// <summary>
/// Team context's side of the values observed in traffic (E4.7), the branches the Gherkin does not reach: a dictionary
/// revised with one more value whatever its line endings or shape, the discards shared with the team memory, and what is
/// refused without being written.
/// </summary>
public sealed class TrafficValueHandlersTests
{
    private static readonly TeamSpaceId Team = new("payments-team");

    private readonly InMemoryTeamFolderTexts folder = new();
    private readonly RecordedMemoryJournal journal = new();
    private readonly ReviseTeamFolder revise;

    public TrafficValueHandlersTests()
    {
        revise = new ReviseTeamFolder(folder, folder, journal);
    }

    [Fact]
    public void RevisesTheDictionaryWithTheValueAsItsLastLine()
    {
        folder.Dictionary(Team, "order-status.csv", "status\nPENDING\nPAID\n");

        Assert.Equal(new TeamFolderRevision(".foundry/dictionaries/order-status.csv", "status\nPENDING\nPAID\n", "status\nPENDING\nPAID\nSHIPPED\n"),
            revise.DictionaryValue(Team, "order-status.csv", "SHIPPED"));
    }

    [Theory]
    [InlineData("status\r\nPENDING\r\n\r\nPAID\r\n\r\n", "status\r\nPENDING\r\n\r\nPAID\r\n\r\nSHIPPED\r\n")]
    [InlineData("status\r\nPENDING\nPAID\r\n", "status\r\nPENDING\nPAID\r\nSHIPPED\r\n")]
    [InlineData("status\r\nPENDING\r\nPAID", "status\r\nPENDING\r\nPAID\r\nSHIPPED\r\n")]
    [InlineData("status\nPENDING\r\nPAID\n", "status\nPENDING\r\nPAID\nSHIPPED\n")]
    public void AddsTheValueKeepingEveryByteOfTheCsvDictionary(string current, string revised)
    {
        folder.Dictionary(Team, "order-status.csv", current);

        Assert.Equal(revised, revise.DictionaryValue(Team, "order-status.csv", "SHIPPED").Revised);
    }

    [Fact]
    public void AddsTheValueToAYamlDictionaryWhoseBlankLinesAreKept()
    {
        folder.Dictionary(Team, "order-status.yaml", "status:\n    - PENDING\n\n    - PAID\n\n");

        Assert.Equal("status:\n    - PENDING\n\n    - PAID\n\n    - SHIPPED\n", revise.DictionaryValue(Team, "order-status.yaml", "SHIPPED").Revised);
    }

    [Fact]
    public void RefusesADictionaryTheTeamSpaceDoesNotHaveOrAValueNoDictionaryCouldHold()
    {
        folder.Dictionary(Team, "order-status.csv", "status\nPAID\n");

        Assert.Throws<DictionaryNotFoundException>(() => revise.DictionaryValue(Team, " ", "SHIPPED"));
        Assert.Throws<DictionaryNotFoundException>(() => revise.DictionaryValue(Team, null, "SHIPPED"));
        Assert.Throws<DictionaryNotFoundException>(() => revise.DictionaryValue(Team, "other.csv", "SHIPPED"));
        Assert.Throws<DictionaryNotFoundException>(() => revise.DictionaryValue(new TeamSpaceId("claims-team"), "order-status.csv", "SHIPPED"));
        Assert.Throws<DictionaryNotReadableException>(() => revise.DictionaryValue(Team, "order-status.csv", "A\nB"));
        Assert.Throws<DictionaryNotReadableException>(() => revise.DictionaryValue(Team, "order-status.csv", null));
    }

    [Fact]
    public void DiscardsAValueForGoodAndGivesItBackToItsTeamSpaceOnly()
    {
        new DiscardTeamValueUseCase(journal).Handle(new DiscardTeamValueCommand(Team, "order.status", "DELAYED", "Claire"));

        var retrieve = new RetrieveDiscardedValuesUseCase(journal);
        Assert.Equal([new DiscardedValue("order.status", "DELAYED")], retrieve.Retrieve(Team));
        Assert.Empty(retrieve.Retrieve(new TeamSpaceId("claims-team")));
        Assert.Equal(["Claire"], journal.Authors());
    }

    [Fact]
    public void RefusesToDiscardAValueOutOfBoundsAndRecordsNothing()
    {
        var discard = new DiscardTeamValueUseCase(journal);

        Assert.Throws<LearnedValueNotFoundException>(() => discard.Handle(new DiscardTeamValueCommand(Team, "order status", "DELAYED", "Claire")));
        Assert.Empty(journal.Authors());
    }
}
