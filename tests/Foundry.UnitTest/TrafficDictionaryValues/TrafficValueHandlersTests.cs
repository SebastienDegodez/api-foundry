using Foundry.Infrastructure.TeamContext;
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
    private readonly ITeamFolderRevisionSources revise;

    public TrafficValueHandlersTests()
    {
        revise = new TeamFolderRevisionSources(folder, folder, journal);
    }

    [Theory]
    [InlineData("status\r\nPENDING\r\n\r\nPAID\r\n\r\n", "status\r\nPENDING\r\n\r\nPAID\r\n\r\nSHIPPED\r\n")]
    [InlineData("status\r\nPENDING\nPAID\r\n", "status\r\nPENDING\nPAID\r\nSHIPPED\r\n")]
    [InlineData("status\r\nPENDING\r\nPAID", "status\r\nPENDING\r\nPAID\r\nSHIPPED\r\n")]
    public void AddsTheValueKeepingEveryByteOfTheCsvDictionary(string current, string revised)
    {
        folder.Dictionary(Team, "order-status.csv", current);

        Assert.Equal(revised, TeamFolderRevisions.DictionaryValue(revise, Team, "order-status.csv", "SHIPPED").Revised);
    }

    [Fact]
    public void AddsTheValueToAYamlDictionaryWhoseBlankLinesAreKept()
    {
        folder.Dictionary(Team, "order-status.yaml", "status:\n    - PENDING\n\n    - PAID\n\n");

        Assert.Equal(
            "status:\n    - PENDING\n\n    - PAID\n\n    - SHIPPED\n",
            TeamFolderRevisions.DictionaryValue(revise, Team, "order-status.yaml", "SHIPPED").Revised);
    }

    [Fact]
    public void RefusesADictionaryTheTeamSpaceDoesNotHaveOrAValueNoDictionaryCouldHold()
    {
        folder.Dictionary(Team, "order-status.csv", "status\nPAID\n");

        Assert.Throws<DictionaryNotFoundException>(() => TeamFolderRevisions.DictionaryValue(revise, Team, " ", "SHIPPED"));
        Assert.Throws<DictionaryNotFoundException>(() => TeamFolderRevisions.DictionaryValue(revise, Team, null, "SHIPPED"));
        Assert.Throws<DictionaryNotFoundException>(() => TeamFolderRevisions.DictionaryValue(revise, Team, "other.csv", "SHIPPED"));
        Assert.Throws<DictionaryNotFoundException>(()
            => TeamFolderRevisions.DictionaryValue(revise, new TeamSpaceId("claims-team"), "order-status.csv", "SHIPPED"));
        Assert.Throws<DictionaryNotReadableException>(() => TeamFolderRevisions.DictionaryValue(revise, Team, "order-status.csv", "A\nB"));
        Assert.Throws<DictionaryNotReadableException>(() => TeamFolderRevisions.DictionaryValue(revise, Team, "order-status.csv", null));
    }

    [Fact]
    public async Task RefusesToDiscardAValueOutOfBoundsAndRecordsNothing()
    {
        var discard = new DiscardTeamValueUseCase(journal);

        await Assert.ThrowsAsync<LearnedValueNotFoundException>(()
            => discard.HandleAsync(new DiscardTeamValueCommand(Team, "order status", "DELAYED", "Claire"), TestContext.Current.CancellationToken));
        Assert.Empty(journal.Authors());
    }
}
