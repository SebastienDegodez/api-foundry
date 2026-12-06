using Foundry.Application.Proposal;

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
    public void AForgeThatRefusesFoundrysPermissionStopsTheMergeForGood()
    {
        AutomaticMergeSteps merge = AwaitingTheForge();
        merge.TheForgeFailsWhileTheStatusIsRead(new ForgePermissionMissingException("pull_requests: write"));
        merge.FoundryRetries();
        merge.TheMergeIs("stopped");
        merge.TheJournalKeeps(Team, Example, "automatic_merge_stopped", "team rule", "11:02", "forge-refused · ForgePermissionMissing");
    }

    [Fact]
    public void AnUnexpectedForgeFailureLeavesTheMergeAwaitingTheNextRetry()
    {
        AutomaticMergeSteps merge = AwaitingTheForge();
        merge.TheForgeFailsWhileTheStatusIsRead(new InvalidOperationException("forge unreachable"));
        merge.FoundryRetries();
        merge.TheMergeIs("awaiting");
        merge.TheForgeWillSayReady("a1b2c3d");
        merge.FoundryRetries();
        merge.TheMergeIs("merged");
    }

    [Fact]
    public void AnExpiredMergeStopsWithoutAskingTheForge()
    {
        AutomaticMergeSteps merge = AwaitingTheForge();
        merge.TheTimeIsDaysLater("11:03", 7);
        merge.FoundryRetries();
        merge.TheForgeWasAsked(1);
        merge.TheMergeIs("stopped");
        merge.TheJournalKeeps(Team, Example, "automatic_merge_stopped", "team rule", "11:03", 7, "expired · PT168H");
    }

    [Fact]
    public void ARepositoryTheTeamNoLongerListsStopsTheMergeBeforeTheForgeIsAsked()
    {
        AutomaticMergeSteps merge = AwaitingTheForge();
        merge.TheTeamWrites(Team, NotListed);
        merge.FoundryRetries();
        merge.TheForgeWasAsked(1);
        merge.TheMergeIs("stopped");
        merge.TheJournalKeeps(Team, Example, "automatic_merge_stopped", "team rule", "11:02", "not-team-repository");
    }

    [Fact]
    public void ARepositoryNoLongerTheTeamsNamesTheStopBeforeTheProposal()
    {
        AutomaticMergeSteps merge = AwaitingTheForge();
        merge.KarimCancels(Example);
        merge.TheTeamWrites(Team, NotListed);
        merge.FoundryRetries();
        merge.TheJournalKeeps(Team, Example, "automatic_merge_stopped", "team rule", "11:02", "not-team-repository");
    }

    [Fact]
    public void TheProposalNamesTheStopBeforeAFailedCheck()
    {
        AutomaticMergeSteps merge = AwaitingTheForge();
        merge.KarimCancels(Example);
        merge.ACheckNowFails();
        merge.FoundryRetries();
        merge.TheJournalKeeps(Team, Example, "automatic_merge_stopped", "team rule", "11:02", "not-accepted-by-rule");
    }

    /// <summary>A merge Foundry took for the pull request it opened, which waits for the forge's required checks.</summary>
    private static AutomaticMergeSteps AwaitingTheForge()
    {
        AutomaticMergeSteps merge = new();
        merge.TheTimeIs("11:02");
        merge.TheAdministratorBinds(Repository, Team);
        merge.TheTeamWrites(Team, Allowed);
        merge.TheTeamGenerates(Team, Example, 4, "contract");
        merge.TheForgeWillSay("en attente", "required checks are running");
        merge.KarimOpensThePullRequest(Repository);
        merge.TheMergeIs("awaiting");
        return merge;
    }
}
