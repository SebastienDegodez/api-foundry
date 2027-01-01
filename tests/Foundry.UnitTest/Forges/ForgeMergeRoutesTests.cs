using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Forges;

namespace Foundry.UnitTest.Forges;

/// <summary>
/// A pull request Foundry opened is read and merged by the gateway of its base repository's forge (E4.3), asynchronously as
/// synchronously; a forge without a gateway is unavailable, naming it.
/// </summary>
public sealed class ForgeMergeRoutesTests
{
    [Fact]
    public async Task The_status_the_merge_and_the_closing_go_to_the_gateway_of_the_base_repositorys_forge()
    {
        var token = TestContext.Current.CancellationToken;
        var routes = new ForgeMergeRoutes(new Dictionary<Forge, IPullRequestMergesGateway>
        {
            [Forge.GitHub] = new Saying("github"),
            [Forge.AzureDevOps] = new Saying("azure-devops"),
        });

        Assert.Equal("github", (await routes.StatusOfAsync(On(Forge.GitHub, "payments/order-api"), token)).Words);
        Assert.Equal("azure-devops", (await routes.StatusOfAsync(On(Forge.AzureDevOps, "contoso/Payments/order-api"), token)).Words);
        Assert.Equal("github", (await routes.MergeAsync(On(Forge.GitHub, "payments/order-api"), token)).Words);
        Assert.Equal("azure-devops", (await routes.MergeAsync(On(Forge.AzureDevOps, "contoso/Payments/order-api"), token)).Words);
        Assert.True(await routes.CloseAsync(On(Forge.GitHub, "payments/order-api"), token));
        Assert.False(await routes.CloseAsync(On(Forge.AzureDevOps, "contoso/Payments/order-api"), token));
    }

    [Fact]
    public async Task A_forge_without_gateway_is_unavailable_asynchronously()
    {
        var token = TestContext.Current.CancellationToken;
        var routes = new ForgeMergeRoutes(new Dictionary<Forge, IPullRequestMergesGateway> { [Forge.GitHub] = new Saying("github") });
        var onAzure = On(Forge.AzureDevOps, "contoso/Payments/order-api");

        Assert.Equal(Forge.AzureDevOps, (await Assert.ThrowsAsync<ForgeUnavailableException>(async () => await routes.StatusOfAsync(onAzure, token))).Forge);
        Assert.Equal(Forge.AzureDevOps, (await Assert.ThrowsAsync<ForgeUnavailableException>(async () => await routes.MergeAsync(onAzure, token))).Forge);
    }

    private static PullRequestLocation On(Forge forge, string repository) =>
        new(new PullRequestBranches(RepositoryBranch.Of(forge, repository, "main"), new BranchName("foundry/examples")),
            new Uri("https://forge.example/pull/7"), new PullRequestPin("7", new MergeCommit("abc123")));

    private sealed class Saying(string words) : IPullRequestMergesGateway
    {
        public ValueTask<bool> CloseAsync(PullRequestLocation pullRequest, CancellationToken cancellationToken) => ValueTask.FromResult(words == "github");

        public ForgePullRequestStatus StatusOf(PullRequestLocation pullRequest) => new("7", "abc123", MergeReadiness.Ready, words);

        public ValueTask<ForgePullRequestStatus> StatusOfAsync(PullRequestLocation pullRequest, CancellationToken cancellationToken) =>
            ValueTask.FromResult(StatusOf(pullRequest));

        public ForgeMergeResult Merge(PullRequestLocation pullRequest) => new(ForgeMergeOutcome.Merged, words);

        public ValueTask<ForgeMergeResult> MergeAsync(PullRequestLocation pullRequest, CancellationToken cancellationToken) =>
            ValueTask.FromResult(Merge(pullRequest));
    }
}
