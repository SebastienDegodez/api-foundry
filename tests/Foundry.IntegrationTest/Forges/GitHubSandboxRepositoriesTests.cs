using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Forges;
using Foundry.Infrastructure.GitHub;
using Foundry.IntegrationTest.Containers;

namespace Foundry.IntegrationTest.Forges;

/// <summary>
/// The sandbox repository of the mocks of the partners on GitHub as the GitHub App (FR-604), against GitHub simulated by a
/// real Microcks in a container (<see cref="GitHubSimulation"/>, PRD §11 Tests), whose dispatchers check every token and every
/// write. Only a pull request whose commits are all the App's, whoever opened it, checked by the workflow at its very head and
/// that GitHub would merge, is ready; a listing that is cut is a failure, never a repository with fewer files.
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
        // Neither the one of the same branch of a fork, nor that of another branch, nor that onto another branch.
        var mocks = Assert.Single(reading.Mocks);
        Assert.Equal((SandboxPullRequest.MocksBranch, 1, Head, new Uri("https://github.com/acme-org/sandbox/pull/1"), SandboxProposalState.Ready, new DateTimeOffset(2026, 12, 9, 14, 2, 0, TimeSpan.Zero)),
            (mocks.Branch, mocks.Number, mocks.Head, mocks.Address, mocks.State, mocks.CheckedAt));
        Assert.True(mocks.Change.IsThatOf(new SandboxChange(
            [
                new SandboxFile("mocks/acme-payments--lumen-bank/openapi.json", new BlobId("6b910238d97e092522aed543180db1048244cb3b")),
                new SandboxFile("mocks/new--lumen-bank/openapi.json", new BlobId("5120b0bee0033713564e43e8a59a6b062bab3b0c")),
            ],
            ["mocks/acme-refunds--lumen-bank/examples.yaml", "mocks/old--lumen-bank/openapi.json"])));
    }

    [Theory]
    [InlineData("other", SandboxProposalState.Ready)]
    [InlineData("red", SandboxProposalState.Refused)]
    [InlineData("held", SandboxProposalState.Held)]
    [InlineData("pushed", SandboxProposalState.Outdated)]
    [InlineData("behind", SandboxProposalState.Outdated)]
    [InlineData("draft", SandboxProposalState.Outdated)]
    public async Task A_pull_request_is_known_by_its_commits_its_check_and_its_merge_and_not_by_who_opened_it(string repository, SandboxProposalState state) =>
        Assert.Equal(state, Assert.Single((await Read(repository)).Mocks).State);

    // What tells how long ago to propose the same change again.
    [Fact]
    public async Task A_check_that_did_not_succeed_is_dated_too() =>
        Assert.Equal(new DateTimeOffset(2026, 12, 9, 14, 2, 0, TimeSpan.Zero), Assert.Single((await Read("red")).Mocks).CheckedAt);

    [Fact]
    public async Task A_repository_without_a_commit_has_no_file()
    {
        var reading = await Read("empty");

        Assert.Empty(reading.Files);
        Assert.Empty(reading.Mocks);
        Assert.Null(reading.WorkflowPullRequest);
    }

    [Fact]
    public async Task A_listing_GitHub_cuts_is_a_failure_and_not_a_repository_with_fewer_files() =>
        await Assert.ThrowsAsync<SandboxForgeUnavailableException>(() => Read("cut"));

    // none: a new branch and a new pull request; ready: both are there already, and are rewritten; race: another replica opens
    // the pull request meanwhile; draft: the one open is a draft, closed before another is opened; empty: a README of one line comes first. The simulation refuses any other write.
    [Theory]
    [InlineData("none", "POST git/trees", "POST git/commits", "POST git/refs", "POST pulls")]
    [InlineData("ready", "POST git/trees", "POST git/commits", "POST git/refs", "PATCH git/refs/heads/foundry/mocks", "PATCH pulls/1")]
    [InlineData("race", "POST git/trees", "POST git/commits", "POST git/refs", "POST pulls")]
    [InlineData("draft", "POST git/trees", "POST git/commits", "POST git/refs", "PATCH pulls/7", "POST pulls")]
    [InlineData("empty", "PUT contents/README.md", "POST git/trees", "POST git/commits", "POST git/refs", "POST pulls")]
    public async Task The_mocks_are_proposed_in_one_commit_from_one_branch(string repository, params string[] writes) =>
        Assert.Equal(writes, await WritesOf(repository, forge => forge.ProposeAsync(Named(repository), new SandboxPullRequest(SandboxPullRequest.MocksBranch, new SandboxWords("Mocks", "1 mock"),
            [new SandboxText("mocks/acme-payments--lumen-bank/openapi.json", "{}")], ["mocks/acme-refunds--lumen-bank/openapi.json"]), TestContext.Current.CancellationToken)));

    // Past a million characters in one tree, the simulation takes the next file as a blob.
    [Fact]
    public async Task A_file_too_large_for_the_tree_is_sent_apart() =>
        Assert.Equal(["POST git/blobs", "POST git/trees", "POST git/commits", "POST git/refs", "POST pulls"], await WritesOf("none", forge => forge.ProposeAsync(Named("none"),
            new SandboxPullRequest(SandboxPullRequest.MocksBranch, new SandboxWords("Mocks", "1 mock"),
                [new SandboxText("mocks/acme-payments--lumen-bank/examples.yaml", new string('a', 1_000_000)), new SandboxText("mocks/acme-payments--lumen-bank/openapi.json", "{}")],
                ["mocks/acme-refunds--lumen-bank/openapi.json"]), TestContext.Current.CancellationToken)));

    [Fact]
    public async Task The_workflow_is_proposed_with_the_right_to_write_workflows() =>
        Assert.Equal(["POST git/trees", "POST git/commits", "POST git/refs", "POST pulls"], await WritesOf("none", forge => forge.ProposeAsync(Named("none"),
            new SandboxPullRequest(Workflow, new SandboxWords("Workflow", "To review"), [new SandboxText(".github/workflows/foundry-mocks.yml", "name: foundry-mocks\n")], []),
            TestContext.Current.CancellationToken)));

    [Fact]
    public async Task A_pull_request_is_merged_at_the_head_that_was_read_and_left_when_its_head_moved()
    {
        var log = new Told();
        await Forge(log).MergeAsync(Named("ready"), Proposal(Head), TestContext.Current.CancellationToken);
        await Forge(log).MergeAsync(Named("moved"), Proposal(Head), TestContext.Current.CancellationToken);
        await Forge(log).MergeAsync(Named("moved"), Proposal(Head), TestContext.Current.CancellationToken);

        Assert.Empty(log.Warnings);
    }

    // Asked again at each pass: the first refusal may pass by itself, and the next ones are told once for each head.
    [Fact]
    public async Task A_merge_GitHub_keeps_refusing_is_told_once_with_its_reason()
    {
        var log = new Told();
        var forge = Forge(log);
        await forge.MergeAsync(Named("refusing"), Proposal(Head), TestContext.Current.CancellationToken);
        Assert.Empty(log.Warnings);
        for (var pass = 0; pass < 3; pass++)
        {
            await forge.MergeAsync(Named("refusing"), Proposal(Head), TestContext.Current.CancellationToken);
        }

        Assert.Equal(["GitHub refuses to merge https://github.com/acme-org/sandbox/pull/1, which stays open: Merge commits are not allowed on this repository."], log.Warnings);
    }

    [Fact]
    public async Task A_pull_request_with_nothing_left_to_change_is_closed() =>
        Assert.Equal(["PATCH pulls/1"], await WritesOf("ready", forge => forge.CloseAsync(Named("ready"), Proposal(Head), TestContext.Current.CancellationToken)));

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
        new(SandboxPullRequest.MocksBranch, 1, head, new Uri("https://github.com/acme-org/sandbox/pull/1"), new SandboxChange([], []), SandboxProposalState.Ready);

    private Task<SandboxReading> Read(string repository) => Forge().ReadAsync(Named(repository), Workflow, TestContext.Current.CancellationToken);

    private static RepositoryName Named(string repository) => new(Domain.SharedKernel.Forge.GitHub, "acme-org/sandbox-" + repository);

    private static GitHubAppKey Key() => GitHubAppKey.FromFile(GitHubSimulation.AppId, GitHubAppKeys.Pkcs1File());

    private ISandboxRepositoryForgeGateway Forge() => Forge(new Told());

    private ISandboxRepositoryForgeGateway Forge(Told log) => Forge(GitHubSimulation.Simulation.Url(infrastructure), log);

    private static ISandboxRepositoryForgeGateway Forge(Uri github, Told log) => GitHubAccess.Of(github, TimeSpan.FromSeconds(5), Key(), log).Sandbox!;

    /// <summary>Each write this exchange sends to the repository, in order, by its method and its path there; the simulation checks what it holds.</summary>
    private async Task<IReadOnlyList<string>> WritesOf(string repository, Func<ISandboxRepositoryForgeGateway, Task> exchange)
    {
        var simulation = GitHubSimulation.Simulation.Url(infrastructure);
        using var relay = new MicrocksRelay(new Uri(simulation, "/"));
        await exchange(Forge(new Uri(relay.Address, simulation.AbsolutePath), new Told()));

        var inside = "/repos/acme-org/sandbox-" + repository + "/";
        return [.. relay.Requests.Where(request => !request.StartsWith("GET ", StringComparison.Ordinal) && request.Contains(inside, StringComparison.Ordinal))
            .Select(request => request.Split(' ')[0] + " " + request[(request.IndexOf(inside, StringComparison.Ordinal) + inside.Length)..])];
    }

    private sealed class Told : IForgeLog
    {
        internal List<string> Warnings { get; } = [];

        public void Info(string message)
        {
        }

        public void Warn(string message) => Warnings.Add(message);
    }
}
