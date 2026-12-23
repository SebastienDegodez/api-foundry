using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.AotCheck;

/// <summary>An automatic merge written, listed and read back natively by the adapter of a storage mode: its JSON is generated at build time.</summary>
internal static class AutomaticMergeChecks
{
    public static async Task KeptByAsync(IAutomaticMergeRepository merges, TeamSpaceId team)
    {
        var merge = AutomaticMerge.Awaiting(new ProposalId("proposal-1"), team,
            new PullRequestLocation(new PullRequestBranches(RepositoryBranch.Of(Forge.GitHub, "payments/order-api", "main"), new BranchName("foundry/7f3a9c2e")),
                new Uri("https://github.com/payments/order-api/pull/7"), new PullRequestPin("7", new MergeCommit("a1b2c3d"))), DateTimeOffset.UnixEpoch);
        await merges.SaveAsync(merge, CheckToken.Token);
        var kept = await merges.FindAsync(merge.ProposalId(), team, CheckToken.Token);
        Assert.That(kept is not null && kept.PullRequest() == merge.PullRequest() && kept.Status() == merge.Status()
            && (await merges.AwaitingAsync(CheckToken.Token)).Count == 1, merges.GetType().Name + " did not give the automatic merge back");
    }
}
