using Foundry.Application.Proposal;
using Foundry.Infrastructure.Proposals;
using Microsoft.Extensions.Configuration;

namespace Foundry.UnitTest.AutomaticMerge;

/// <summary>
/// The paths of the automatic merge no scenario of automatic-merge.feature reads, driven through its bindings: a forge that
/// refuses Foundry's permission, a forge that fails otherwise, a merge expired before the forge is read, a repository the
/// team no longer lists, and which hold names the stop when several keep the merge.
/// </summary>
public sealed class MergeAutomaticallyTests
{
    private const string Team = "payments-team";
    private const string Repository = "payments/order-api";
    private const string Example = "Order created";

    private const string Allowed = """
        confidenceThreshold: 0.90
        autoAccept: true
        autoMerge: true
        repositories:
          github:
            - payments/order-api
        """;

    private const string NotListed = """
        confidenceThreshold: 0.90
        autoAccept: true
        autoMerge: true
        repositories:
          github:
            - payments/common-api
        """;

    [Fact]
    public async Task AForgeThatRefusesFoundrysPermissionStopsTheMergeForGood()
    {
        AutomaticMergeSteps merge = await AwaitingTheForge();
        merge.TheForgeFailsWhileTheStatusIsRead(new ForgePermissionMissingException("pull_requests: write"));
        await merge.FoundryRetries();
        await merge.TheMergeIs("stopped");
        merge.TheJournalKeeps(Team, Example, "automatic_merge_stopped", "team rule", "11:02", "forge-refused · ForgePermissionMissing");
    }

    [Fact]
    public async Task AnUnexpectedForgeFailureLeavesTheMergeAwaitingTheNextRetry()
    {
        AutomaticMergeSteps merge = await AwaitingTheForge();
        merge.TheForgeFailsWhileTheStatusIsRead(new InvalidOperationException("forge unreachable"));
        await merge.FoundryRetries();
        await merge.TheMergeIs("awaiting");
        Assert.Equal(["7f3a9c2e-order-api"], merge.LeftToTheNextRetry);
        merge.TheForgeWillSayReady("a1b2c3d");
        await merge.FoundryRetries();
        await merge.TheMergeIs("merged");
    }

    // The journal fails while the refusal is kept: the round goes on with the other merges, and the next one stops this merge.
    [Fact]
    public async Task ARefusalTheJournalCannotKeepLeavesTheMergeToTheNextRetryAndFailsNoRound()
    {
        AutomaticMergeSteps merge = await AwaitingTheForge();
        merge.TheJournalWillMiss(1);
        merge.TheForgeFailsWhileTheStatusIsRead(new ForgePermissionMissingException("pull_requests: write"));
        await merge.FoundryRetries();
        await merge.TheMergeIs("awaiting");
        Assert.Equal(["7f3a9c2e-order-api"], merge.LeftToTheNextRetry);
        merge.TheForgeFailsWhileTheStatusIsRead(new ForgePermissionMissingException("pull_requests: write"));
        await merge.FoundryRetries();
        await merge.TheMergeIs("stopped");
    }

    [Fact]
    public async Task AMergeWhoseProposalIsNoLongerKeptIsForgottenAtTheNextRetry()
    {
        AutomaticMergeSteps merge = await AwaitingTheForge();
        merge.TheForgeWillSayReady("a1b2c3d");
        Assert.True(merge.AMergeIsKept);
        merge.TheProposalIsPastItsRetention();
        await merge.FoundryRetries();
        Assert.False(merge.AMergeIsKept);
        Assert.Empty(merge.LeftToTheNextRetry);
    }

    [Fact]
    public async Task AMergeThatCannotBeHeldIsLeftToTheNextRetryAndFailsNoRound()
    {
        AutomaticMergeSteps merge = await AwaitingTheForge();
        merge.TheForgeWillSayReady("a1b2c3d");
        merge.TheStateDoesNotAnswer = true;
        await merge.FoundryRetries();
        await merge.TheMergeIs("awaiting");
        Assert.Equal(["7f3a9c2e-order-api"], merge.LeftToTheNextRetry);
        merge.TheStateDoesNotAnswer = false;
        await merge.FoundryRetries();
        await merge.TheMergeIs("merged");
    }

    // The stop for a moved head ends the attempt: nothing more is tried on the stopped merge, nothing left to a retry
    [Fact]
    public async Task AMergeStoppedForAMovedHeadGoesNoFurther()
    {
        AutomaticMergeSteps merge = await AwaitingTheForge();
        merge.TheForgeWillSayReady("e4f5a6b");
        await merge.FoundryRetries();
        await merge.TheMergeIs("stopped");
        merge.TheForgeMergedNothing();
        merge.TheJournalKeeps(Team, Example, "automatic_merge_stopped", "team rule", "11:02", "head-changed · #42 · e4f5a6b");
        Assert.Empty(merge.LeftToTheNextRetry);
    }

    // The forge merged what the rule asked: the merge is the rule's, never also stopped as merged by a person
    [Fact]
    public async Task AMergeTheRuleAskedThatTheForgeSaysMergedIsMergedAndNothingMore()
    {
        AutomaticMergeSteps merge = await AwaitingTheForge();
        merge.TheForgeWillSayReadyThenAnswer("a1b2c3d", ForgeMergeOutcome.Pending);
        await merge.FoundryRetries();
        await merge.TheMergeIs("merging");
        merge.TheForgeWillSayMerged("9f8e7d6", "a1b2c3d");
        await merge.FoundryRetries();
        await merge.TheMergeIs("merged");
        merge.TheJournalKeeps(Team, Example, "automatically_merged", "team rule", "11:02", ScriptedForge.Address + " · 9f8e7d6");
        Assert.Empty(merge.LeftToTheNextRetry);
    }

    [Fact]
    public async Task AMergeTheForgeCompletesPastTheAgeIsMergedNotExpired()
    {
        AutomaticMergeSteps merge = await AwaitingTheForge(TimeSpan.FromHours(1));
        merge.TheForgeWillSayReadyThenAnswer("a1b2c3d", ForgeMergeOutcome.Pending);
        await merge.FoundryRetries();
        await merge.TheMergeIs("merging");
        merge.TheTimeIs("12:03");
        merge.TheForgeWillSayMerged("9f8e7d6", "a1b2c3d");
        await merge.FoundryRetries();
        await merge.TheMergeIs("merged");
    }

    [Fact]
    public void AMergeAwaitsSevenDaysUnlessSet() =>
        Assert.Equal(TimeSpan.FromDays(7), AutomaticMergeAge.Of(new ConfigurationBuilder().Build()));

    // Taken at 11:02: at its very age the merge still awaits, a minute later it is given up, with the age as the reason.
    [Theory]
    [InlineData(90, "12:32", "12:33", "PT1H30M")]
    [InlineData(120, "13:02", "13:03", "PT2H")]
    public async Task AMergeIsGivenUpPastTheAgeTheInstanceSets(int minutes, string atItsAge, string past, string reason)
    {
        AutomaticMergeSteps merge = await AwaitingTheForge(TimeSpan.FromMinutes(minutes));
        merge.TheTimeIs(atItsAge);
        await merge.FoundryRetries();
        await merge.TheMergeIs("awaiting");
        merge.TheTimeIs(past);
        await merge.FoundryRetries();
        await merge.TheMergeIs("stopped");
        merge.TheJournalKeeps(Team, Example, "automatic_merge_stopped", "team rule", past, "expired · " + reason);
    }

    [Fact]
    public async Task AnExpiredMergeStopsWithoutAskingTheForge()
    {
        AutomaticMergeSteps merge = await AwaitingTheForge();
        merge.TheTimeIsDaysLater("11:03", 7);
        await merge.FoundryRetries();
        merge.TheForgeWasAsked(1);
        await merge.TheMergeIs("stopped");
        merge.TheJournalKeeps(Team, Example, "automatic_merge_stopped", "team rule", "11:03", 7, "expired · PT168H");
    }

    [Fact]
    public async Task ARepositoryTheTeamNoLongerListsStopsTheMergeBeforeTheForgeIsAsked()
    {
        AutomaticMergeSteps merge = await AwaitingTheForge();
        merge.TheTeamWrites(Team, NotListed);
        await merge.FoundryRetries();
        merge.TheForgeWasAsked(1);
        await merge.TheMergeIs("stopped");
        merge.TheJournalKeeps(Team, Example, "automatic_merge_stopped", "team rule", "11:02", "not-team-repository");
    }

    [Fact]
    public async Task ARepositoryNoLongerTheTeamsNamesTheStopBeforeTheProposal()
    {
        AutomaticMergeSteps merge = await AwaitingTheForge();
        await merge.KarimCancels(Example);
        merge.TheTeamWrites(Team, NotListed);
        await merge.FoundryRetries();
        merge.TheJournalKeeps(Team, Example, "automatic_merge_stopped", "team rule", "11:02", "not-team-repository");
    }

    [Fact]
    public async Task TheProposalNamesTheStopBeforeAFailedCheck()
    {
        AutomaticMergeSteps merge = await AwaitingTheForge();
        await merge.KarimCancels(Example);
        merge.ACheckNowFails();
        await merge.FoundryRetries();
        merge.TheJournalKeeps(Team, Example, "automatic_merge_stopped", "team rule", "11:02", "not-accepted-by-rule");
    }

    // A shutdown that comes after the forge merged, between the journal entry and the save, must not leave the journal
    // ahead of the store: nothing retries the merge afterwards.
    [Fact]
    public async Task AShutdownAfterTheForgeMergedStillSavesTheMergeTheJournalKeeps()
    {
        AutomaticMergeSteps merge = await AwaitingTheForge();
        merge.TheForgeWillSayReady("a1b2c3d");
        using CancellationTokenSource stop = new();

        await merge.FoundryRetriesUntilTheJournalStopsIt(stop);

        Assert.True(stop.IsCancellationRequested);
        await merge.TheMergeIs("merged");
        merge.TheJournalKeeps(Team, Example, "automatically_merged", "team rule", "11:02", ScriptedForge.Address + " · 9f8e7d6");
    }

    /// <summary>A merge Foundry took for the pull request it opened, which waits for the forge's required checks.</summary>
    private static async Task<AutomaticMergeSteps> AwaitingTheForge(TimeSpan? maximumAge = null)
    {
        AutomaticMergeSteps merge = new(maximumAge ?? TimeSpan.FromDays(7));
        merge.TheTimeIs("11:02");
        merge.TheAdministratorBinds(Repository, Team);
        merge.TheTeamWrites(Team, Allowed);
        merge.TheTeamGenerates(Team, Example, 4, "contract");
        merge.TheForgeWillSay("en attente", "required checks are running");
        await merge.KarimOpensThePullRequest(Repository);
        await merge.TheMergeIs("awaiting");
        return merge;
    }
}
