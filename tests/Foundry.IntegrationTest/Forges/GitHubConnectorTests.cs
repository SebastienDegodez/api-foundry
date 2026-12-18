using Foundry.Application.Design.Published;
using Foundry.Application.Proposal;
using Foundry.Application.Design;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.GitHub;
using Foundry.IntegrationTest.Containers;

namespace Foundry.IntegrationTest.Forges;

/// <summary>
/// The GitHub connector (E1.1, E1.5) against GitHub simulated by a real Microcks in a container (PRD §11 Tests): the file
/// read is the one the branch holds, the pull request is opened with the frozen title and body, and every refusal GitHub
/// gives is told by its name. The simulation (GitHub's official description, its dispatchers and answers) is linked from
/// tests/Resources.
/// </summary>
[Collection(SharedInfrastructure.MicrocksCollection)]
public sealed class GitHubConnectorTests(SharedInfrastructure infrastructure) : IAsyncLifetime, IClassFixture<StartedContainers>
{
    private const string AppId = GitHubSimulation.AppId;
    private const string Pushed = "8d2f3b6c4e5a7f9b1c3d4e5f6a7b8c9d0e1f2a3b";
    private const string Examples = "apiVersion: mocks.microcks.io/v1alpha1\nkind: APIExamples\nmetadata:\n  name: Order API\n  version: '1.3'\noperations: {}\n";

    private static ForgeSimulation Simulation => GitHubSimulation.Simulation;

    private static readonly HttpClient Http = new();
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);
    private static readonly RepositoryBranch Main = RepositoryBranch.Of(Forge.GitHub, "payments/order-api", "main");
    private static readonly PullRequestText Reviewed = new("foundry: examples for Order API 1.3", "Exemples relus par Karim.");

    private static int mainGivenBack;

    /// <summary>A class before this one may have pushed to main of the shared simulation.</summary>
    public async ValueTask InitializeAsync()
    {
        if (Interlocked.Exchange(ref mainGivenBack, 1) == 0)
        {
            await GiveMainItsContractBackAsync();
        }
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task Reads_the_contract_file_as_the_branch_holds_it()
    {
        var contract = await Access().Contracts.ContractAtAsync(ContractLocation.Of(Forge.GitHub, "payments/order-api", "main", "openapi.yaml"), TestContext.Current.CancellationToken);

        Assert.NotNull(contract);
        Assert.Equal("openapi.yaml", contract.Name);
        Assert.Equal(await File.ReadAllTextAsync(SharedInfrastructure.Simulation("reference/order-api-1.3-microcks/order-api-1.3.yaml"), TestContext.Current.CancellationToken), contract.Content);
    }

    [Fact]
    public async Task Refuses_a_branch_that_already_exists()
    {
        var refusal = await Assert.ThrowsAsync<PullRequestBranchExistsException>(async () => await Access().PullRequests.OpenAsync(Delivery(Main, "taken", Reviewed), TestContext.Current.CancellationToken));

        Assert.Equal(new BranchName("foundry/order-api-1.3-taken"), refusal.Branch);
    }

    [Fact]
    public async Task Tells_a_branch_the_repository_rules_refuse_apart_from_one_that_exists()
    {
        var refusal = await Assert.ThrowsAsync<ForgeRulesRefusedException>(async () => await Access().PullRequests.OpenAsync(Delivery(Main, "guarded", Reviewed), TestContext.Current.CancellationToken));

        Assert.Equal(new BranchName("foundry/order-api-1.3-guarded"), refusal.Branch);
    }

    [Fact]
    public async Task Deletes_the_branch_of_a_pull_request_GitHub_does_not_open()
    {
        var before = await Simulation.SettledCallsAsync(infrastructure);

        await Assert.ThrowsAsync<ForgeUnavailableException>(async () => await Access().PullRequests.OpenAsync(Delivery(Main, "unopened", Reviewed), TestContext.Current.CancellationToken));

        // installation, token, base head, base commit, tree, commit, branch, pull request, then the branch deleted
        Assert.Equal(before + 9, await Simulation.SettledCallsAsync(infrastructure));
    }

    [Fact]
    public async Task Sends_nothing_the_simulated_GitHub_does_not_expect()
    {
        var otherTitle = new PullRequestText("foundry: other title", "Exemples relus par Karim.");

        await Assert.ThrowsAsync<ForgeUnavailableException>(async () => await Access().PullRequests.OpenAsync(Delivery(Main, "7f3a9c2e", otherTitle), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Refuses_a_base_branch_or_a_repository_it_cannot_reach()
    {
        var develop = RepositoryBranch.Of(Forge.GitHub, "payments/order-api", "develop");
        var unknown = RepositoryBranch.Of(Forge.GitHub, "payments/unknown-api", "main");

        Assert.Equal(develop, (await Assert.ThrowsAsync<ForgeRepositoryNotFoundException>(async () => await Access().PullRequests.OpenAsync(Delivery(develop, "7f3a9c2e", Reviewed), TestContext.Current.CancellationToken))).Base);
        Assert.Equal(unknown, (await Assert.ThrowsAsync<ForgeRepositoryNotFoundException>(async () => await Access().PullRequests.OpenAsync(Delivery(unknown, "7f3a9c2e", Reviewed), TestContext.Current.CancellationToken))).Base);
    }

    [Fact]
    public async Task A_GitHub_that_does_not_answer_is_unavailable()
    {
        var silent = GitHubAccess.Of(new Uri("http://localhost:1"), Timeout, Key());

        await Assert.ThrowsAsync<RepositoryUnavailableException>(
            () => silent.Contracts.ContractAtAsync(ContractLocation.Of(Forge.GitHub, "payments/order-api", "main", "openapi.yaml"), TestContext.Current.CancellationToken).AsTask());
        await Assert.ThrowsAsync<ForgeUnavailableException>(async () => await silent.PullRequests.OpenAsync(Delivery(Main, "7f3a9c2e", Reviewed), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Without_a_GitHub_App_nothing_is_reachable()
    {
        var none = GitHubAccess.None();

        await Assert.ThrowsAsync<RepositoryUnavailableException>(
            () => none.Contracts.ContractAtAsync(ContractLocation.Of(Forge.GitHub, "payments/order-api", "main", "openapi.yaml"), TestContext.Current.CancellationToken).AsTask());
        await Assert.ThrowsAsync<ForgeUnavailableException>(async () => await none.PullRequests.OpenAsync(Delivery(Main, "7f3a9c2e", Reviewed), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Opens_the_pull_request_pinned_by_its_number_and_the_commit_Foundry_pushed()
    {
        var opened = await Access().PullRequests.OpenAsync(Delivery(Main, "7f3a9c2e", Reviewed), TestContext.Current.CancellationToken);

        Assert.Equal(new PullRequestPin("42", new MergeCommit(Pushed)), opened.Pin);
    }

    [Fact]
    public async Task Reads_a_ready_pull_request_by_its_number_then_merges_it_with_the_commit_Foundry_pushed()
    {
        var merges = Access().Merges;
        var pullRequest = Pinned(Main, "42", Pushed);

        Assert.Equal(new ForgePullRequestStatus("42", Pushed, MergeReadiness.Ready, "clean"), await merges.StatusOfAsync(pullRequest, TestContext.Current.CancellationToken));
        Assert.Equal(new ForgeMergeResult(ForgeMergeOutcome.Merged, "9f8e7d6c5b4a39281706f5e4d3c2b1a098765432"), await merges.MergeAsync(pullRequest, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Tells_a_pull_request_that_waits_is_in_conflict_closed_or_merged_already()
    {
        var merges = Access().Merges;

        Assert.Equal(MergeReadiness.Waiting, (await merges.StatusOfAsync(Pinned(Main, "51", Pushed), TestContext.Current.CancellationToken)).Readiness);
        Assert.Equal(new ForgePullRequestStatus("52", Pushed, MergeReadiness.Blocked, "dirty"), await merges.StatusOfAsync(Pinned(Main, "52", Pushed), TestContext.Current.CancellationToken));
        Assert.Equal(new ForgePullRequestStatus("56", Pushed, MergeReadiness.Closed, "closed"), await merges.StatusOfAsync(Pinned(Main, "56", Pushed), TestContext.Current.CancellationToken));
        Assert.Equal(new ForgePullRequestStatus("57", Pushed, MergeReadiness.Merged, "9f8e7d6c5b4a39281706f5e4d3c2b1a098765432"), await merges.StatusOfAsync(Pinned(Main, "57", Pushed), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Tells_a_pull_request_whose_base_is_no_longer_the_branch_Foundry_opened_it_on_retargeted()
    {
        var merges = Access().Merges;

        Assert.Equal(new ForgePullRequestStatus("58", Pushed, MergeReadiness.Retargeted, "release/1.x"), await merges.StatusOfAsync(Pinned(Main, "58", Pushed), TestContext.Current.CancellationToken));
        Assert.Equal(new ForgePullRequestStatus("42", Pushed, MergeReadiness.Retargeted, "main"),
            await merges.StatusOfAsync(Pinned(RepositoryBranch.Of(Forge.GitHub, "payments/order-api", "release/1.x"), "42", Pushed), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Reads_the_commit_pushed_on_the_branch_after_Foundrys_as_its_head() =>
        Assert.Equal(new ForgePullRequestStatus("55", "c3d4e5f6a7b8c9d0e1f2a3b4c5d6e7f8a9b0c1d2", MergeReadiness.Ready, "clean"),
            await Access().Merges.StatusOfAsync(Pinned(Main, "55", Pushed), TestContext.Current.CancellationToken));

    [Fact]
    public async Task A_merge_GitHub_refuses_or_whose_head_moved_is_not_merged()
    {
        var merges = Access().Merges;

        Assert.Equal(new ForgeMergeResult(ForgeMergeOutcome.Refused, "At least 1 approving review is required by reviewers with write access."),
            await merges.MergeAsync(Pinned(Main, "53", Pushed), TestContext.Current.CancellationToken));
        Assert.Equal(ForgeMergeOutcome.Moved, (await merges.MergeAsync(Pinned(Main, "54", Pushed), TestContext.Current.CancellationToken)).Outcome);
    }

    [Fact]
    public async Task A_merge_of_another_head_than_the_commit_Foundry_pushed_is_never_accepted() =>
        Assert.Equal(ForgeMergeOutcome.Refused, (await Access().Merges.MergeAsync(Pinned(Main, "42", "0000000000000000000000000000000000000000"), TestContext.Current.CancellationToken)).Outcome);

    [Fact]
    public async Task Reads_no_pull_request_of_a_repository_the_App_cannot_write_or_does_not_reach()
    {
        var readOnly = RepositoryBranch.Of(Forge.GitHub, "payments/order-api-read-only", "main");
        var unknown = RepositoryBranch.Of(Forge.GitHub, "payments/unknown-api", "main");

        await Assert.ThrowsAsync<ForgePermissionMissingException>(async () => await Access().Merges.StatusOfAsync(Pinned(readOnly, "42", Pushed), TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<ForgeRepositoryNotFoundException>(async () => await Access().Merges.StatusOfAsync(Pinned(unknown, "42", Pushed), TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<ForgeUnavailableException>(async () => await GitHubAccess.None().Merges.StatusOfAsync(Pinned(Main, "42", Pushed), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Opens_the_pull_request_asynchronously_pinned_by_its_number_and_the_commit_Foundry_pushed()
    {
        var opened = await Access().PullRequests.OpenAsync(Delivery(Main, "7f3a9c2e", Reviewed), TestContext.Current.CancellationToken);

        Assert.Equal(new PullRequestPin("42", new MergeCommit(Pushed)), opened.Pin);
    }

    [Fact]
    public async Task Refuses_asynchronously_a_branch_that_exists_or_that_the_repository_rules_refuse()
    {
        var token = TestContext.Current.CancellationToken;

        var taken = await Assert.ThrowsAsync<PullRequestBranchExistsException>(async () => await Access().PullRequests.OpenAsync(Delivery(Main, "taken", Reviewed), token));
        var guarded = await Assert.ThrowsAsync<ForgeRulesRefusedException>(async () => await Access().PullRequests.OpenAsync(Delivery(Main, "guarded", Reviewed), token));

        Assert.Equal(new BranchName("foundry/order-api-1.3-taken"), taken.Branch);
        Assert.Equal(new BranchName("foundry/order-api-1.3-guarded"), guarded.Branch);
    }

    [Fact]
    public async Task Deletes_asynchronously_the_branch_of_a_pull_request_GitHub_does_not_open()
    {
        var token = TestContext.Current.CancellationToken;
        var before = await Simulation.SettledCallsAsync(infrastructure);

        await Assert.ThrowsAsync<ForgeUnavailableException>(async () => await Access().PullRequests.OpenAsync(Delivery(Main, "unopened", Reviewed), token));

        Assert.Equal(before + 9, await Simulation.SettledCallsAsync(infrastructure));
    }

    [Fact]
    public async Task Refuses_asynchronously_a_base_branch_or_a_repository_it_cannot_reach_a_GitHub_that_does_not_answer_and_a_missing_App()
    {
        var token = TestContext.Current.CancellationToken;
        var develop = RepositoryBranch.Of(Forge.GitHub, "payments/order-api", "develop");
        var unknown = RepositoryBranch.Of(Forge.GitHub, "payments/unknown-api", "main");
        var silent = GitHubAccess.Of(new Uri("http://localhost:1"), Timeout, Key());

        Assert.Equal(develop, (await Assert.ThrowsAsync<ForgeRepositoryNotFoundException>(async () => await Access().PullRequests.OpenAsync(Delivery(develop, "7f3a9c2e", Reviewed), token))).Base);
        Assert.Equal(unknown, (await Assert.ThrowsAsync<ForgeRepositoryNotFoundException>(async () => await Access().PullRequests.OpenAsync(Delivery(unknown, "7f3a9c2e", Reviewed), token))).Base);
        await Assert.ThrowsAsync<ForgeUnavailableException>(async () => await silent.PullRequests.OpenAsync(Delivery(Main, "7f3a9c2e", Reviewed), token));
        await Assert.ThrowsAsync<ForgeRepositoryNotFoundException>(async () => await Access().PullRequests.OpenAsync(
            Delivery(RepositoryBranch.Of(Forge.AzureDevOps, "contoso/Payments/order-api", "main"), "7f3a9c2e", Reviewed), token));
    }

    [Fact]
    public async Task Rewrites_the_replay_pull_request_open_from_its_branch_with_one_more_commit_and_its_new_text()
    {
        var before = await Simulation.SettledCallsAsync(infrastructure);

        var address = await Access().Updates.UpdateAsync(Replay("3.0.0"), TestContext.Current.CancellationToken);

        Assert.Equal(new Uri("https://github.com/paiements/acme-payments/pull/483"), address);
        // installation, token, open pull request, branch head, head commit, tree, commit, branch moved, pull request rewritten
        Assert.Equal(before + 9, await Simulation.SettledCallsAsync(infrastructure));
    }

    [Fact]
    public async Task Rewrites_nothing_when_no_pull_request_is_open_from_the_branch()
    {
        var before = await Simulation.SettledCallsAsync(infrastructure);

        Assert.Null(await Access().Updates.UpdateAsync(Replay("4.0.0"), TestContext.Current.CancellationToken));
        // installation, token, open pull requests: none
        Assert.Equal(before + 3, await Simulation.SettledCallsAsync(infrastructure));
    }

    [Fact]
    public async Task Reads_asynchronously_a_ready_pull_request_by_its_number_then_merges_it_with_the_commit_Foundry_pushed()
    {
        var token = TestContext.Current.CancellationToken;
        var merges = Access().Merges;
        var pullRequest = Pinned(Main, "42", Pushed);

        Assert.Equal(new ForgePullRequestStatus("42", Pushed, MergeReadiness.Ready, "clean"), await merges.StatusOfAsync(pullRequest, token));
        Assert.Equal(new ForgeMergeResult(ForgeMergeOutcome.Merged, "9f8e7d6c5b4a39281706f5e4d3c2b1a098765432"), await merges.MergeAsync(pullRequest, token));
    }

    [Fact]
    public async Task Tells_asynchronously_a_pull_request_that_waits_is_in_conflict_closed_merged_already_or_retargeted()
    {
        var token = TestContext.Current.CancellationToken;
        var merges = Access().Merges;

        Assert.Equal(MergeReadiness.Waiting, (await merges.StatusOfAsync(Pinned(Main, "51", Pushed), token)).Readiness);
        Assert.Equal(new ForgePullRequestStatus("52", Pushed, MergeReadiness.Blocked, "dirty"), await merges.StatusOfAsync(Pinned(Main, "52", Pushed), token));
        Assert.Equal(new ForgePullRequestStatus("56", Pushed, MergeReadiness.Closed, "closed"), await merges.StatusOfAsync(Pinned(Main, "56", Pushed), token));
        Assert.Equal(new ForgePullRequestStatus("57", Pushed, MergeReadiness.Merged, "9f8e7d6c5b4a39281706f5e4d3c2b1a098765432"), await merges.StatusOfAsync(Pinned(Main, "57", Pushed), token));
        Assert.Equal(new ForgePullRequestStatus("58", Pushed, MergeReadiness.Retargeted, "release/1.x"), await merges.StatusOfAsync(Pinned(Main, "58", Pushed), token));
    }

    [Fact]
    public async Task A_merge_GitHub_refuses_or_whose_head_moved_is_not_merged_asynchronously()
    {
        var token = TestContext.Current.CancellationToken;
        var merges = Access().Merges;

        Assert.Equal(new ForgeMergeResult(ForgeMergeOutcome.Refused, "At least 1 approving review is required by reviewers with write access."),
            await merges.MergeAsync(Pinned(Main, "53", Pushed), token));
        Assert.Equal(ForgeMergeOutcome.Moved, (await merges.MergeAsync(Pinned(Main, "54", Pushed), token)).Outcome);
    }

    [Fact]
    public async Task Reads_asynchronously_no_pull_request_of_a_repository_the_App_cannot_write_or_does_not_reach()
    {
        var token = TestContext.Current.CancellationToken;
        var readOnly = RepositoryBranch.Of(Forge.GitHub, "payments/order-api-read-only", "main");
        var unknown = RepositoryBranch.Of(Forge.GitHub, "payments/unknown-api", "main");
        var silent = GitHubAccess.Of(new Uri("http://localhost:1"), Timeout, Key());

        await Assert.ThrowsAsync<ForgePermissionMissingException>(async () => await Access().Merges.StatusOfAsync(Pinned(readOnly, "42", Pushed), token));
        await Assert.ThrowsAsync<ForgeRepositoryNotFoundException>(async () => await Access().Merges.StatusOfAsync(Pinned(unknown, "42", Pushed), token));
        await Assert.ThrowsAsync<ForgeRepositoryNotFoundException>(async () => await Access().Merges.StatusOfAsync(
            Pinned(RepositoryBranch.Of(Forge.AzureDevOps, "contoso/Payments/order-api", "main"), "42", Pushed), token));
        await Assert.ThrowsAsync<ForgeUnavailableException>(async () => await silent.Merges.MergeAsync(Pinned(Main, "42", Pushed), token));
        await Assert.ThrowsAsync<ForgeUnavailableException>(async () => await GitHubAccess.None().Merges.StatusOfAsync(Pinned(Main, "42", Pushed), token));
    }

    /// <summary>
    /// Gives main its contract back, as the tests that push to it do when they end: the dispatchers' store of the shared
    /// Microcks forgets what a test before this one pushed.
    /// </summary>
    private async Task GiveMainItsContractBackAsync()
    {
        using var revert = new StringContent("{\"message\":\"Revert Order API on main\",\"branch\":\"main\"}", new System.Net.Http.Headers.MediaTypeHeaderValue("application/json"));
        using var answer = await Http.PutAsync(new Uri(Simulation.Url(infrastructure) + "/repos/payments/order-api/contents/openapi.yaml"), revert, TestContext.Current.CancellationToken);
        Assert.True((int)answer.StatusCode == 200, "the GitHub simulation did not give main back: " + (int)answer.StatusCode);
    }

    private static PullRequestLocation Pinned(RepositoryBranch @base, string number, string head) =>
        new(new PullRequestBranches(@base, new BranchName("foundry/order-api-1.3-7f3a9c2e")),
            new Uri("https://github.com/payments/order-api/pull/" + number),
            new PullRequestPin(number, new MergeCommit(head)));

    private GitHubAccess Access() => GitHubAccess.Of(Simulation.Url(infrastructure), Timeout, Key());

    private static GitHubAppKey Key() => GitHubAppKey.FromFile(AppId, GitHubAppKeys.Pkcs1File());

    /// <summary>The replay of acme-payments at this version, from its branch onto main of paiements/acme-payments: one example written, one left out (FR-302).</summary>
    private static global::Foundry.Domain.Proposal.PullRequestDelivery Replay(string version) => new(
        new PullRequestBranches(RepositoryBranch.Of(Forge.GitHub, "paiements/acme-payments", "main"), new BranchName("foundry/replay/acme-payments-" + version)),
        new PullRequestChange(
            CommitFiles.Of(new ProposedFiles([new ProposedFile($"examples/acme-payments-{version}.examples.yaml",
                $"apiVersion: mocks.microcks.io/v1alpha1\nkind: APIExamples\nmetadata:\n  name: acme-payments\n  version: {version}\n")])),
            new PullRequestText(
                $"Rejeu acme-payments {version}",
                $"1 exemple vérifié de acme-payments 2.4.1 rejoué pour la {version}.\n\n1 exemple d'opérations retirées, non rejoué.")));

    private static global::Foundry.Domain.Proposal.PullRequestDelivery Delivery(RepositoryBranch @base, string proposal, PullRequestText text)
    {
        var content = new ProposedContent(
            new ProposalSubject(ApiIdentity.Of("Order API", "1.3"), new FileStem("order-api-1.3")),
            new ProposedFiles([new ProposedFile("examples/order-api-1.3.examples.yaml", Examples)]),
            new CoverageReport([]));
        return global::Foundry.Domain.Proposal.PullRequestDelivery.Of(@base, new ProposalId(proposal), new ApprovedSnapshot(new DeliveryContent(content, text)));
    }
}
