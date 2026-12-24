using Foundry.UnitTest.Authorization;
using Foundry.Application.Proposal;
using Foundry.Infrastructure.Proposal;
using Foundry.Infrastructure.TeamContext;
using Foundry.Application.TeamSpace;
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
        revise = new TeamFolderRevisionSources(new TeamSpaceFolderTexts(folder), new TeamSpaceMemory(folder, journal));
    }

    [Theory]
    [InlineData("status\r\nPENDING\r\n\r\nPAID\r\n\r\n", "status\r\nPENDING\r\n\r\nPAID\r\n\r\nSHIPPED\r\n")]
    [InlineData("status\r\nPENDING\nPAID\r\n", "status\r\nPENDING\nPAID\r\nSHIPPED\r\n")]
    [InlineData("status\r\nPENDING\r\nPAID", "status\r\nPENDING\r\nPAID\r\nSHIPPED\r\n")]
    public async Task AddsTheValueKeepingEveryByteOfTheCsvDictionary(string current, string revised)
    {
        folder.Dictionary(Team, "order-status.csv", current);

        Assert.Equal(revised, (await TeamFolderRevisions.DictionaryValueAsync(DictionaryReads.Of(revise), Team, "order-status.csv", "SHIPPED", TestContext.Current.CancellationToken)).Revised);
    }

    [Fact]
    public async Task AddsTheValueToAYamlDictionaryWhoseBlankLinesAreKept()
    {
        folder.Dictionary(Team, "order-status.yaml", "status:\n    - PENDING\n\n    - PAID\n\n");

        Assert.Equal(
            "status:\n    - PENDING\n\n    - PAID\n\n    - SHIPPED\n",
            (await TeamFolderRevisions.DictionaryValueAsync(DictionaryReads.Of(revise), Team, "order-status.yaml", "SHIPPED", TestContext.Current.CancellationToken)).Revised);
    }

    [Fact]
    public async Task RefusesADictionaryTheTeamSpaceDoesNotHaveOrAValueNoDictionaryCouldHold()
    {
        folder.Dictionary(Team, "order-status.csv", "status\nPAID\n");

        await Assert.ThrowsAsync<DictionaryNotFoundException>(() => TeamFolderRevisions.DictionaryValueAsync(DictionaryReads.Of(revise), Team, " ", "SHIPPED", TestContext.Current.CancellationToken).AsTask());
        await Assert.ThrowsAsync<DictionaryNotFoundException>(() => TeamFolderRevisions.DictionaryValueAsync(DictionaryReads.Of(revise), Team, null, "SHIPPED", TestContext.Current.CancellationToken).AsTask());
        await Assert.ThrowsAsync<DictionaryNotFoundException>(() => TeamFolderRevisions.DictionaryValueAsync(DictionaryReads.Of(revise), Team, "other.csv", "SHIPPED", TestContext.Current.CancellationToken).AsTask());
        await Assert.ThrowsAsync<DictionaryNotFoundException>(() => TeamFolderRevisions.DictionaryValueAsync(DictionaryReads.Of(revise), new TeamSpaceId("claims-team"), "order-status.csv", "SHIPPED", TestContext.Current.CancellationToken).AsTask());
        await Assert.ThrowsAsync<DictionaryNotReadableException>(() => TeamFolderRevisions.DictionaryValueAsync(DictionaryReads.Of(revise), Team, "order-status.csv", "A\nB", TestContext.Current.CancellationToken).AsTask());
        await Assert.ThrowsAsync<DictionaryNotReadableException>(() => TeamFolderRevisions.DictionaryValueAsync(DictionaryReads.Of(revise), Team, "order-status.csv", null, TestContext.Current.CancellationToken).AsTask());
    }

    [Fact]
    public async Task RefusesToDiscardAValueOutOfBoundsAndRecordsNothing()
    {
        var discard = new DiscardTeamValueUseCase(journal, Contributor.OfTheTeam);

        await Assert.ThrowsAsync<LearnedValueNotFoundException>(()
            => discard.HandleAsync(new DiscardTeamValueCommand(Team, "order status", "DELAYED", "Claire"), TestContext.Current.CancellationToken));
        Assert.Empty(journal.Authors());
    }
}
