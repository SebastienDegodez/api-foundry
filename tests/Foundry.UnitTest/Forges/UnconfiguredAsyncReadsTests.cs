using Foundry.Application.Design.Published;
using Foundry.Application.Catalogue;
using Foundry.Application.Proposal;
using Foundry.Application.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.AzureDevOps;
using Foundry.Infrastructure.GitHub;
using Foundry.Infrastructure.Microcks;

namespace Foundry.UnitTest.Forges;

/// <summary>
/// Without a GitHub App, an Azure DevOps token or a Microcks, every asynchronous read is unavailable and says so, as its
/// synchronous twin does (E1.1, E2.10): the failure travels with the awaited task, never as a blocked thread.
/// </summary>
public sealed class UnconfiguredAsyncReadsTests
{
    private static readonly ContractLocation OnGitHub = ContractLocation.Of(Forge.GitHub, "payments/order-api", "main", "openapi.yaml");
    private static readonly RepositoryName GitHubRepository = new(Forge.GitHub, "payments/order-api");
    private static readonly OpenPullRequest Open = new(7, new Uri("https://github.example.com/payments/order-api/pull/7"), "feature");

    [Fact]
    public async Task Without_a_github_app_every_read_is_unavailable_asynchronously()
    {
        var token = TestContext.Current.CancellationToken;
        var none = GitHubAccess.None();
        var branch = RepositoryBranch.Of(Forge.GitHub, "payments/order-api", "main");

        Assert.Equal(Forge.GitHub, (await Assert.ThrowsAsync<RepositoryUnavailableException>(async () => await none.Contracts.ContractAtAsync(OnGitHub, token))).Forge);
        Assert.Equal(Forge.GitHub, (await Assert.ThrowsAsync<RepositoryUnavailableException>(async () => await none.Files.FilesOnAsync(branch, token))).Forge);
        Assert.Equal(Forge.GitHub, (await Assert.ThrowsAsync<RepositoryUnavailableException>(async () => await none.PullRequestReads.OpenOnAsync(GitHubRepository, token))).Forge);
        Assert.Equal(Forge.GitHub, (await Assert.ThrowsAsync<RepositoryUnavailableException>(async () => await none.PullRequestReads.ContractsOfAsync(GitHubRepository, Open, token))).Forge);
        Assert.Equal(Forge.GitHub, (await Assert.ThrowsAsync<RepositoryUnavailableException>(async () => await none.PullRequestReads.OutcomeOfAsync(GitHubRepository, 7, token))).Forge);
    }

    [Fact]
    public async Task Without_an_azure_devops_token_every_read_is_unavailable_asynchronously()
    {
        var token = TestContext.Current.CancellationToken;
        var none = AzureDevOpsAccess.None();
        var azureRepository = new RepositoryName(Forge.AzureDevOps, "contoso/Payments/order-api");
        var branch = RepositoryBranch.Of(Forge.AzureDevOps, "contoso/Payments/order-api", "main");
        var location = ContractLocation.Of(Forge.AzureDevOps, "contoso/Payments/order-api", "main", "openapi.yaml");

        Assert.Equal(Forge.AzureDevOps, (await Assert.ThrowsAsync<RepositoryUnavailableException>(async () => await none.Contracts.ContractAtAsync(location, token))).Forge);
        Assert.Equal(Forge.AzureDevOps, (await Assert.ThrowsAsync<RepositoryUnavailableException>(async () => await none.Files.FilesOnAsync(branch, token))).Forge);
        Assert.Equal(Forge.AzureDevOps, (await Assert.ThrowsAsync<RepositoryUnavailableException>(async () => await none.PullRequestReads.OpenOnAsync(azureRepository, token))).Forge);
        Assert.Equal(Forge.AzureDevOps, (await Assert.ThrowsAsync<RepositoryUnavailableException>(async () => await none.PullRequestReads.ContractsOfAsync(azureRepository, Open, token))).Forge);
        Assert.Equal(Forge.AzureDevOps, (await Assert.ThrowsAsync<RepositoryUnavailableException>(async () => await none.PullRequestReads.OutcomeOfAsync(azureRepository, 7, token))).Forge);
    }

    [Fact]
    public async Task Without_a_github_app_no_pull_request_is_opened_nor_merged_asynchronously()
    {
        var token = TestContext.Current.CancellationToken;
        var none = GitHubAccess.None();

        Assert.Equal(Forge.GitHub, (await Assert.ThrowsAsync<ForgeUnavailableException>(async () => await none.PullRequests.OpenAsync(Delivery(Forge.GitHub, "payments/order-api"), token))).Forge);
        Assert.Equal(Forge.GitHub, (await Assert.ThrowsAsync<ForgeUnavailableException>(async () => await none.Merges.StatusOfAsync(Location(Forge.GitHub, "payments/order-api"), token))).Forge);
        Assert.Equal(Forge.GitHub, (await Assert.ThrowsAsync<ForgeUnavailableException>(async () => await none.Merges.MergeAsync(Location(Forge.GitHub, "payments/order-api"), token))).Forge);
    }

    [Fact]
    public async Task Without_an_azure_devops_token_no_pull_request_is_opened_nor_merged_asynchronously()
    {
        var token = TestContext.Current.CancellationToken;
        var none = AzureDevOpsAccess.None();

        Assert.Equal(Forge.AzureDevOps, (await Assert.ThrowsAsync<ForgeUnavailableException>(async () => await none.PullRequests.OpenAsync(Delivery(Forge.AzureDevOps, "contoso/Payments/order-api"), token))).Forge);
        Assert.Equal(Forge.AzureDevOps, (await Assert.ThrowsAsync<ForgeUnavailableException>(async () => await none.Merges.StatusOfAsync(Location(Forge.AzureDevOps, "contoso/Payments/order-api"), token))).Forge);
        Assert.Equal(Forge.AzureDevOps, (await Assert.ThrowsAsync<ForgeUnavailableException>(async () => await none.Merges.MergeAsync(Location(Forge.AzureDevOps, "contoso/Payments/order-api"), token))).Forge);
    }

    [Fact]
    public async Task Without_microcks_the_examples_are_unavailable_asynchronously()
    {
        var token = TestContext.Current.CancellationToken;
        var microcks = new NoMicrocks();

        await Assert.ThrowsAsync<MicrocksUnavailableException>(async () => await microcks.VersionsOfAsync(new ApiName("Order API"), token));
        await Assert.ThrowsAsync<MicrocksUnavailableException>(async () => await microcks.ExamplesOfAsync(ApiIdentity.Of("Order API", "1.3"), token));
    }

    private static global::Foundry.Domain.Proposal.PullRequestDelivery Delivery(Forge forge, string repository)
    {
        var content = new ProposedContent(
            new ProposalSubject(ApiIdentity.Of("Order API", "1.3"), new FileStem("order-api-1.3")),
            new ProposedFiles([]), new CoverageReport([]));
        return global::Foundry.Domain.Proposal.PullRequestDelivery.Of(RepositoryBranch.Of(forge, repository, "main"), new ProposalId("7f3a9c2e"),
            new ApprovedSnapshot(new DeliveryContent(content, new PullRequestText("foundry: examples for Order API 1.3", ""))));
    }

    private static PullRequestLocation Location(Forge forge, string repository) =>
        new(new PullRequestBranches(RepositoryBranch.Of(forge, repository, "main"), new BranchName("foundry/examples")),
            new Uri("https://forge.example/pull/7"), new PullRequestPin("7", new MergeCommit("abc123")));

    [Fact]
    public async Task Without_microcks_every_read_is_unavailable_asynchronously()
    {
        var token = TestContext.Current.CancellationToken;
        var microcks = new NoMicrocks();

        await Assert.ThrowsAsync<MicrocksUnavailableException>(async () => await microcks.ImportedApisAsync(token));
        await Assert.ThrowsAsync<MicrocksUnavailableException>(async () => await microcks.ServedApisAsync(token));
        await Assert.ThrowsAsync<MicrocksUnavailableException>(async () => await microcks.ContractOfAsync(ApiIdentity.Of("Order API", "1.3"), token));
        await Assert.ThrowsAsync<MicrocksUnavailableException>(async () => await microcks.ServiceOfAsync(ApiIdentity.Of("Order API", "1.3"), token));
    }
}
