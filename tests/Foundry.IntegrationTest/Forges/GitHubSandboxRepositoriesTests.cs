using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.GitHub;
using Foundry.IntegrationTest.Containers;

namespace Foundry.IntegrationTest.Forges;

/// <summary>
/// The sandbox repository of the mocks of the partners on GitHub as the GitHub App (FR-604), against GitHub simulated by a
/// real Microcks in a container (<see cref="GitHubSimulation"/>, PRD §11 Tests), whose dispatchers check every token and every
/// write. Only a pull request the App opened, whose commits are all its own, checked by the workflow at its very head and that
/// GitHub would merge, is ready; a listing that is cut is a failure, never a repository with fewer files.
/// </summary>
[Collection(SharedInfrastructure.MicrocksCollection)]
public sealed class GitHubSandboxRepositoriesTests(SharedInfrastructure infrastructure) : IClassFixture<StartedContainers>
{
    private const string Head = "be5132db8833838af9f129cb14f87de5afa3300b";
    private static readonly BranchName Workflow = new("foundry/workflow-0123456789ab");

    [Fact]
    public async Task The_files_of_the_default_branch_and_the_pull_requests_of_Foundry_are_read()
    {
        var reading = await Read("ready");

        Assert.True(reading.HasWorkflow);
        Assert.True(reading.Files.Holds([new SandboxFile("mocks/acme-payments--lumen-bank/openapi.json", new BlobId("5cff45adffd0291c0e0be719a592d39c923a9466"))]));
        Assert.Equal(4, reading.Files.Count());
        Assert.Equal(new Uri("https://github.com/acme-org/sandbox/pull/9"), reading.WorkflowPullRequest);
        Assert.Equal((1, Head, new Uri("https://github.com/acme-org/sandbox/pull/1"), SandboxProposalState.Ready),
            (reading.Mocks!.Number, reading.Mocks.Head, reading.Mocks.Address, reading.Mocks.State));
        Assert.True(reading.Mocks.Change.IsThatOf(new SandboxChange(
            [
                new SandboxFile("mocks/acme-payments--lumen-bank/openapi.json", new BlobId("6b910238d97e092522aed543180db1048244cb3b")),
                new SandboxFile("mocks/new--lumen-bank/openapi.json", new BlobId("5120b0bee0033713564e43e8a59a6b062bab3b0c")),
            ],
            ["mocks/acme-refunds--lumen-bank/examples.yaml", "mocks/old--lumen-bank/openapi.json"])));
    }

    [Theory]
    [InlineData("other", SandboxProposalState.Waiting)]
    [InlineData("red", SandboxProposalState.Waiting)]
    [InlineData("pushed", SandboxProposalState.Outdated)]
    [InlineData("behind", SandboxProposalState.Outdated)]
    public async Task A_pull_request_of_another_person_or_red_or_moved_or_behind_is_never_ready(string repository, SandboxProposalState state) =>
        Assert.Equal(state, (await Read(repository)).Mocks!.State);

    [Fact]
    public async Task A_repository_without_a_commit_has_no_file()
    {
        var reading = await Read("empty");

        Assert.Empty(reading.Files);
        Assert.Null(reading.Mocks);
        Assert.Null(reading.WorkflowPullRequest);
    }

    [Fact]
    public async Task A_listing_GitHub_cuts_is_a_failure_and_not_a_repository_with_fewer_files() =>
        await Assert.ThrowsAsync<SandboxForgeUnavailableException>(() => Read("cut"));

    // none: a new branch and a new pull request; ready: both are there already, and are rewritten; race: another replica opens
    // the pull request meanwhile; empty: a README of one line comes first. The simulation refuses any other write.
    [Theory]
    [InlineData("none")]
    [InlineData("ready")]
    [InlineData("race")]
    [InlineData("empty")]
    public async Task The_mocks_are_proposed_in_one_commit_from_one_branch(string repository) =>
        await Forge().ProposeAsync(Named(repository), new SandboxPullRequest(SandboxPullRequest.MocksBranch, new SandboxWords("Mocks", "1 mock"),
            [new SandboxText("mocks/acme-payments--lumen-bank/openapi.json", "{}")], ["mocks/acme-refunds--lumen-bank/openapi.json"]), TestContext.Current.CancellationToken);

    [Fact]
    public async Task The_workflow_is_proposed_with_the_right_to_write_workflows() =>
        await Forge().ProposeAsync(Named("none"), new SandboxPullRequest(Workflow, new SandboxWords("Workflow", "To review"),
            [new SandboxText(".github/workflows/foundry-mocks.yml", "name: foundry-mocks\n")], []), TestContext.Current.CancellationToken);

    [Fact]
    public async Task A_pull_request_is_merged_at_the_head_that_was_read_and_left_when_its_head_moved()
    {
        Assert.True(await Forge().MergeAsync(Named("ready"), Proposal(Head), TestContext.Current.CancellationToken));
        Assert.False(await Forge().MergeAsync(Named("moved"), Proposal(Head), TestContext.Current.CancellationToken));
        Assert.False(await Forge().MergeAsync(Named("ready"), Proposal("c0ffee"), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task A_pull_request_with_nothing_left_to_change_is_closed() =>
        await Forge().CloseAsync(Named("ready"), Proposal(Head), TestContext.Current.CancellationToken);

    [Fact]
    public async Task Every_right_the_App_misses_is_named()
    {
        var refused = await Assert.ThrowsAsync<SandboxRightMissingException>(() => Forge().RequireRightsAsync(Named("rights"), TestContext.Current.CancellationToken));

        Assert.Equal(["pull_requests: write", "workflows: write", "checks: read"], refused.Missing);
        await Forge().RequireRightsAsync(Named("ready"), TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task A_repository_the_App_is_not_installed_on_one_of_another_forge_and_a_GitHub_that_does_not_answer_are_told_apart()
    {
        var cancellation = TestContext.Current.CancellationToken;
        var silent = GitHubAccess.Of(new Uri("http://127.0.0.1:9"), TimeSpan.FromSeconds(5), Key()).Sandbox!;

        await Assert.ThrowsAsync<SandboxRepositoryNotReachableException>(() => Forge().RequireRightsAsync(new RepositoryName(Domain.SharedKernel.Forge.GitHub, "payments/unknown-api"), cancellation));
        await Assert.ThrowsAsync<SandboxForgeNotServedException>(() => Forge().RequireRightsAsync(new RepositoryName(Domain.SharedKernel.Forge.AzureDevOps, "acme/mocks/sandbox"), cancellation));
        await Assert.ThrowsAsync<SandboxForgeUnavailableException>(() => silent.ReadAsync(Named("ready"), Workflow, cancellation));
    }

    private static SandboxProposal Proposal(string head) =>
        new(1, head, new Uri("https://github.com/acme-org/sandbox/pull/1"), new SandboxChange([], []), SandboxProposalState.Ready);

    private Task<SandboxReading> Read(string repository) => Forge().ReadAsync(Named(repository), Workflow, TestContext.Current.CancellationToken);

    private static RepositoryName Named(string repository) => new(Domain.SharedKernel.Forge.GitHub, "acme-org/sandbox-" + repository);

    private static GitHubAppKey Key() => GitHubAppKey.FromFile(GitHubSimulation.AppId, GitHubAppKeys.Pkcs1File());

    private ISandboxRepositoryForgeGateway Forge() => GitHubAccess.Of(GitHubSimulation.Simulation.Url(infrastructure), TimeSpan.FromSeconds(5), Key()).Sandbox!;
}
