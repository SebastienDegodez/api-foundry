using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.AotCheck;

/// <summary>A pull request remembered and found natively by the adapter of a storage mode: its JSON is generated at build time.</summary>
internal static class OpenedPullRequestChecks
{
    public static async Task KeptByAsync(IOpenedPullRequestsGateway pullRequests, TeamSpaceId team)
    {
        var opened = new TeamPullRequest(new PullRequestOrigin(PullRequestKind.Proposal, new ApiName("order-api")),
            new PullRequestLocation(new PullRequestBranches(RepositoryBranch.Of(Forge.GitHub, "payments/order-api", "main"), new BranchName("foundry/7f3a9c2e")),
                new Uri("https://github.com/payments/order-api/pull/7"), new PullRequestPin("7", new MergeCommit("a1b2c3d"))));
        await pullRequests.RememberAsync(team, opened, CheckToken.Token);
        Assert.That(await pullRequests.FindAsync(team, PullRequestId.Of(opened.Location.Address()), CheckToken.Token) == opened,
            pullRequests.GetType().Name + " did not give the pull request back");
    }
}
