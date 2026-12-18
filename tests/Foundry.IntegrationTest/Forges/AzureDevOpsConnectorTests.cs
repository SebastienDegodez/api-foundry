using Foundry.Application.Design.Published;
using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.AzureDevOps;
using Foundry.IntegrationTest.Containers;

namespace Foundry.IntegrationTest.Forges;

/// <summary>
/// The Azure DevOps connector (E1.1, E1.5) against Azure DevOps simulated by a real Microcks in a container
/// (<see cref="AzureDevOpsSimulation"/>, PRD §11 Tests): the file read is the one the branch holds, one push of the
/// snapshot on its own branch then the pull request, and every refusal Azure DevOps gives is told by its name, the branch
/// Foundry created deleted.
/// </summary>
[Collection(SharedInfrastructure.MicrocksCollection)]
public sealed class AzureDevOpsConnectorTests(SharedInfrastructure infrastructure) : IClassFixture<StartedContainers>
{
    private const string OrderApi = "contoso/Payments/order-api";
    private const string Pushed = "8d2f3b6c4e5a7f9b1c3d4e5f6a7b8c9d0e1f2a3b";
    private const string Examples = "apiVersion: mocks.microcks.io/v1alpha1\nkind: APIExamples\nmetadata:\n  name: Order API\n  version: '1.3'\noperations: {}\n";
    private const string CodeWrite = "Code (Read & Write)";

    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);
    private static readonly RepositoryBranch Main = RepositoryBranch.Of(Forge.AzureDevOps, OrderApi, "main");
    private static readonly ProposedFile ExamplesFile = new("examples/order-api-1.3.examples.yaml", Examples);
    private static readonly PullRequestText Reviewed = new("foundry: examples for Order API 1.3", "Exemples relus par Karim.");
    private static readonly string TeamFolder = SharedInfrastructure.Simulation("team-spaces/payments-qa-team/.foundry");
    private static readonly PullRequestText TeamFolderChange = new("Modifier .foundry/config.yaml", "Modifié dans Foundry par claire : 1 ligne ajoutée, 1 retirée.");

    private static ForgeSimulation Simulation => AzureDevOpsSimulation.Simulation;

    // AC-01 — the contract file as the branch holds it
    [Fact]
    public async Task Reads_the_contract_file_as_the_branch_holds_it()
    {
        var contract = await Contracts().ContractAtAsync(ContractLocation.Of(Forge.AzureDevOps, OrderApi, "main", "openapi.yaml"), TestContext.Current.CancellationToken);

        Assert.NotNull(contract);
        Assert.Equal("openapi.yaml", contract.Name);
        Assert.Equal(await File.ReadAllTextAsync(SharedInfrastructure.Simulation("reference/order-api-1.3-microcks/order-api-1.3.yaml"), TestContext.Current.CancellationToken), contract.Content);
    }

    [Fact]
    public async Task Reads_with_a_token_that_may_only_read_code() =>
        Assert.NotNull(await Access(AzureDevOpsSimulation.ReadToken, "pat").Contracts.ContractAtAsync(ContractLocation.Of(Forge.AzureDevOps, OrderApi, "main", "openapi.yaml"), TestContext.Current.CancellationToken));

    [Fact]
    public async Task Reads_no_repository_of_another_forge()
    {
        var before = await Simulation.SettledCallsAsync(infrastructure);

        Assert.Null(await Contracts().ContractAtAsync(ContractLocation.Of(Forge.GitHub, "payments/order-api", "main", "openapi.yaml"), TestContext.Current.CancellationToken));
        Assert.IsType<ForgeRepositoryNotFoundException>(await Assert.ThrowsAnyAsync<Exception>(async () => await PullRequests().OpenAsync(Delivery(RepositoryBranch.Of(Forge.GitHub, "payments/order-api", "main"), "7f3a9c2e", Reviewed), TestContext.Current.CancellationToken)));

        Assert.Equal(before, await Simulation.SettledCallsAsync(infrastructure));
    }

    // The files of a declared repository, as GitHub's tree gives them (E5.6)
    [Fact]
    public async Task Lists_the_files_of_the_branch_without_its_folders()
    {
        var files = await Access(AzureDevOpsSimulation.ReadToken, "pat").Files.FilesOnAsync(Main, TestContext.Current.CancellationToken);

        Assert.NotNull(files);
        Assert.Equal([".foundry/config.yaml", "openapi.yaml", "claims/openapi.json", "README.md"], files.Paths);
        Assert.False(files.Truncated);
    }

    [Fact]
    public async Task Without_a_token_nothing_is_reachable_for_a_listing_nor_a_read()
    {
        var token = TestContext.Current.CancellationToken;

        await Assert.ThrowsAsync<RepositoryUnavailableException>(async () => await AzureDevOpsAccess.None().Files.FilesOnAsync(Main, token));
        await Assert.ThrowsAsync<RepositoryUnavailableException>(async () => await AzureDevOpsAccess.None().Contracts.ContractAtAsync(
            ContractLocation.Of(Forge.AzureDevOps, OrderApi, "main", "openapi.yaml"), token));
    }

    [Fact]
    public async Task Lists_no_file_of_a_branch_that_does_not_exist_nor_of_another_forge()
    {
        var access = Access(AzureDevOpsSimulation.WriteToken, "pat");

        Assert.Null(await access.Files.FilesOnAsync(RepositoryBranch.Of(Forge.AzureDevOps, OrderApi, "gone"), TestContext.Current.CancellationToken));
        var before = await Simulation.SettledCallsAsync(infrastructure);
        Assert.Null(await access.Files.FilesOnAsync(RepositoryBranch.Of(Forge.GitHub, "payments/order-api", "main"), TestContext.Current.CancellationToken));
        Assert.Equal(before, await Simulation.SettledCallsAsync(infrastructure));
    }

    [Fact]
    public async Task A_listing_the_simulation_does_not_expect_is_unavailable() =>
        await Assert.ThrowsAsync<RepositoryUnavailableException>(
            () => Access(AzureDevOpsSimulation.WriteToken, "pat").Files.FilesOnAsync(RepositoryBranch.Of(Forge.AzureDevOps, OrderApi, "develop"), TestContext.Current.CancellationToken).AsTask());

    [Fact]
    public async Task A_read_the_simulation_does_not_expect_is_unavailable() =>
        await Assert.ThrowsAsync<RepositoryUnavailableException>(
            () => Contracts().ContractAtAsync(ContractLocation.Of(Forge.AzureDevOps, OrderApi, "develop", "openapi.yaml"), TestContext.Current.CancellationToken).AsTask());

    // AC-02 — one push of the snapshot on its own branch, then the pull request, with a service principal's bearer token
    // or with a token that may not evaluate its rights
    [Theory]
    [InlineData(AzureDevOpsSimulation.BearerToken, "bearer", "5b1d0e7a")]
    [InlineData(AzureDevOpsSimulation.CodeToken, "pat", "6c7d8e9f")]
    public async Task Opens_the_pull_request_with_a_bearer_token_or_a_PAT_that_may_not_evaluate_its_rights(string token, string kind, string proposal)
    {
        var opened = await Access(token, kind).PullRequests.OpenAsync(Delivery(Main, proposal, Reviewed), TestContext.Current.CancellationToken);

        Assert.Equal(new BranchName("foundry/order-api-1.3-" + proposal), opened.Branch);
    }

    // FR-302 (Q2) — the replay pull request active from its branch, rewritten: one push from the head of the branch that edits
    // its examples file, then its new title and description
    [Fact]
    public async Task Rewrites_the_replay_pull_request_active_from_its_branch_with_one_push_and_its_new_text()
    {
        var address = await Access(AzureDevOpsSimulation.WriteToken, "pat").Updates.UpdateAsync(Replay("1.4"), TestContext.Current.CancellationToken);

        Assert.Equal(new Uri("https://dev.azure.com/contoso/Payments/_git/order-api/pullrequest/31"), address);
        Assert.Null(await Access(AzureDevOpsSimulation.WriteToken, "pat").Updates.UpdateAsync(Replay("2.0"), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Edits_a_file_the_base_holds_and_adds_the_others()
    {
        var contract = new ProposedFile("openapi.yaml", "openapi: 3.0.3\n");

        var opened = await PullRequests().OpenAsync(Delivery(Main, "3c4d5e6f", Reviewed, [ExamplesFile, contract]), TestContext.Current.CancellationToken);

        Assert.Equal(new BranchName("foundry/order-api-1.3-3c4d5e6f"), opened.Branch);
    }

    // E5.3 — a team folder change: the base holds .foundry/config.yaml as Foundry read it (same blob), so the one file is
    // edited on its own branch
    [Fact]
    public async Task Opens_the_pull_request_of_a_team_folder_change_on_a_base_holding_the_file_as_read()
    {
        var current = await File.ReadAllTextAsync(Path.Combine(TeamFolder, "config.yaml"), TestContext.Current.CancellationToken);
        var file = new RevisedFile(new DocumentPath(".foundry/config.yaml"),
            new FileRevision(current, current.Replace("confidenceThreshold: 0.80", "confidenceThreshold: 0.90", StringComparison.Ordinal)));

        var opened = await PullRequests().OpenAsync(global::Foundry.Domain.Proposal.PullRequestDelivery.Of(Main, file, TeamFolderChange), TestContext.Current.CancellationToken);

        Assert.Equal(new Uri("https://dev.azure.com/contoso/Payments/_git/order-api/pullrequest/42"), opened.Address);
        Assert.Equal(file.Branch(), opened.Branch);
    }

    // E5.3 — the base holds another pastry-names.csv than Foundry's copy: the pull request would revert the lines merged
    // since, so nothing is written
    [Fact]
    public async Task Refuses_a_team_folder_change_whose_file_the_base_holds_otherwise_before_any_write()
    {
        var current = await File.ReadAllTextAsync(Path.Combine(TeamFolder, "dictionaries", "pastry-names.csv"), TestContext.Current.CancellationToken);
        var file = new RevisedFile(new DocumentPath(".foundry/dictionaries/pastry-names.csv"), new FileRevision(current, current + "Paris-Brest\n"));
        var before = await Simulation.SettledCallsAsync(infrastructure);

        var refusal = await Assert.ThrowsAsync<TeamFolderOutdatedException>(async () => await PullRequests().OpenAsync(global::Foundry.Domain.Proposal.PullRequestDelivery.Of(Main, file, TeamFolderChange), TestContext.Current.CancellationToken));

        Assert.Equal(".foundry/dictionaries/pastry-names.csv", refusal.Path);
        Assert.Equal(Main, refusal.Base);
        // repository, rights, base head, the file at the base: no branch, no push
        Assert.Equal(before + 4, await Simulation.SettledCallsAsync(infrastructure));
    }

    // taken: repository, rights, base head, the branch found. raced (created by another client meanwhile): repository,
    // rights, base head, branch absent, file absent at base, the creation refused. Either way no push, and a branch Foundry
    // did not create is left untouched
    [Theory]
    [InlineData("taken", 4)]
    [InlineData("raced", 6)]
    public async Task Refuses_a_branch_that_exists_or_is_created_meanwhile_without_pushing_nor_touching_it(string proposal, long calls)
    {
        var before = await Simulation.SettledCallsAsync(infrastructure);

        var refusal = await Assert.ThrowsAsync<PullRequestBranchExistsException>(async () => await PullRequests().OpenAsync(Delivery(Main, proposal, Reviewed), TestContext.Current.CancellationToken));

        Assert.Equal(new BranchName("foundry/order-api-1.3-" + proposal), refusal.Branch);
        Assert.Equal(before + calls, await Simulation.SettledCallsAsync(infrastructure));
    }

    [Fact]
    public async Task Tells_a_branch_the_repository_policies_refuse_apart_from_one_that_exists()
    {
        var before = await Simulation.SettledCallsAsync(infrastructure);

        var refusal = await Assert.ThrowsAsync<ForgeRulesRefusedException>(async () => await PullRequests().OpenAsync(Delivery(Main, "guarded", Reviewed), TestContext.Current.CancellationToken));

        Assert.Equal(new BranchName("foundry/order-api-1.3-guarded"), refusal.Branch);
        Assert.Equal(before + 6, await Simulation.SettledCallsAsync(infrastructure));
    }

    [Fact]
    public async Task Deletes_the_branch_it_created_when_the_push_is_refused()
    {
        var before = await Simulation.SettledCallsAsync(infrastructure);
        var log = new RecordedForgeLog();

        await Assert.ThrowsAsync<ForgeRulesRefusedException>(async () => await PullRequests(log).OpenAsync(Delivery(Main, "blocked", Reviewed), TestContext.Current.CancellationToken));

        // repository, rights, base head, branch absent, file absent at base, branch created, push refused, then the branch
        // deleted from the base commit
        Assert.Equal(before + 8, await Simulation.SettledCallsAsync(infrastructure));
        Assert.Empty(log.Records);
    }

    [Fact]
    public async Task Leaves_a_branch_moved_by_another_client_and_says_so()
    {
        var log = new RecordedForgeLog();

        Assert.Equal(new BranchName("foundry/order-api-1.3-moved"),
            (await Assert.ThrowsAsync<PullRequestBranchExistsException>(async () => await PullRequests(log).OpenAsync(Delivery(Main, "moved", Reviewed), TestContext.Current.CancellationToken))).Branch);

        var record = Assert.Single(log.Records);
        Assert.Contains("foundry/order-api-1.3-moved", record.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Deletes_the_branch_of_a_pull_request_Azure_DevOps_does_not_open()
    {
        var before = await Simulation.SettledCallsAsync(infrastructure);
        var log = new RecordedForgeLog();

        Assert.Equal(new BranchName("foundry/order-api-1.3-unopened"),
            (await Assert.ThrowsAsync<PullRequestRefusedException>(async () => await PullRequests(log).OpenAsync(Delivery(Main, "unopened", Reviewed), TestContext.Current.CancellationToken))).Branch);

        // repository, rights, base head, branch absent, file absent at base, branch created, push, pull request refused,
        // then the branch deleted from the pushed commit
        Assert.Equal(before + 9, await Simulation.SettledCallsAsync(infrastructure));
        Assert.Empty(log.Records);
    }

    [Fact]
    public async Task Tells_a_branch_it_could_not_delete_without_its_token()
    {
        var log = new RecordedForgeLog();

        Assert.Equal(Forge.AzureDevOps,
            (await Assert.ThrowsAsync<PullRequestRefusedException>(async () => await PullRequests(log).OpenAsync(Delivery(Main, "vanished", Reviewed), TestContext.Current.CancellationToken))).Forge);

        var record = Assert.Single(log.Records);
        Assert.Equal("WARNING", record.Level);
        Assert.Contains("foundry/order-api-1.3-vanished", record.Message, StringComparison.Ordinal);
        Assert.Contains("staleOldObjectId", record.Message, StringComparison.Ordinal);
        Assert.DoesNotContain(AzureDevOpsSimulation.WriteToken, record.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Sends_no_push_nor_pull_request_the_simulated_Azure_DevOps_does_not_expect()
    {
        var otherTitle = new PullRequestText("foundry: other title", "Exemples relus par Karim.");
        var otherBody = new PullRequestText("foundry: examples for Order API 1.3", "Autre description.");

        await Assert.ThrowsAsync<ForgeUnavailableException>(async () => await PullRequests().OpenAsync(Delivery(Main, "1a2b3c4d", otherTitle), TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<ForgeUnavailableException>(async () => await PullRequests().OpenAsync(Delivery(Main, "1a2b3c4d", otherBody), TestContext.Current.CancellationToken));
    }

    // AC-04 — the missing right is named, no branch is left behind
    [Fact]
    public async Task Names_the_missing_right_of_a_token_that_may_neither_evaluate_nor_write_without_leaving_a_branch()
    {
        var before = await Simulation.SettledCallsAsync(infrastructure);

        var refusal = await Assert.ThrowsAsync<ForgePermissionMissingException>(async () => await Access(AzureDevOpsSimulation.ReadToken, "pat").PullRequests.OpenAsync(Delivery(Main, "9e8f7a6b", Reviewed), TestContext.Current.CancellationToken));

        Assert.Equal(CodeWrite, refusal.Permission);
        // repository, rights not evaluated (401), base head, branch absent, file absent at base, the creation of the branch
        // refused: no push, no pull request, no deletion
        Assert.Equal(before + 6, await Simulation.SettledCallsAsync(infrastructure));
    }

    [Fact]
    public async Task Names_the_missing_right_of_an_expired_token_Azure_DevOps_answers_with_its_sign_in_page()
    {
        var before = await Simulation.SettledCallsAsync(infrastructure);
        var expired = Access(AzureDevOpsSimulation.ExpiredToken, "pat");

        var refusal = await Assert.ThrowsAsync<ForgePermissionMissingException>(async () => await expired.PullRequests.OpenAsync(Delivery(Main, "2b3c4d5e", Reviewed), TestContext.Current.CancellationToken));

        Assert.Equal(CodeWrite, refusal.Permission);
        Assert.Equal(before + 1, await Simulation.SettledCallsAsync(infrastructure));
        await Assert.ThrowsAsync<RepositoryUnavailableException>(
            () => expired.Contracts.ContractAtAsync(ContractLocation.Of(Forge.AzureDevOps, OrderApi, "main", "openapi.yaml"), TestContext.Current.CancellationToken).AsTask());
    }

    [Fact]
    public async Task Refuses_a_description_Azure_DevOps_does_not_keep_before_any_call()
    {
        var before = await Simulation.SettledCallsAsync(infrastructure);
        var long4001 = new PullRequestText("foundry: examples for Order API 1.3", new string('x', 4001));

        var refusal = await Assert.ThrowsAsync<PullRequestBodyTooLongException>(async () => await PullRequests().OpenAsync(Delivery(Main, "7f3a9c2e", long4001), TestContext.Current.CancellationToken));

        Assert.Equal(4000, refusal.Limit);
        Assert.Equal(before, await Simulation.SettledCallsAsync(infrastructure));
    }

    [Fact]
    public async Task Sends_a_description_of_exactly_the_length_Azure_DevOps_keeps()
    {
        var long4000 = new PullRequestText("foundry: examples for Order API 1.3", new string('x', 4000));

        // the simulation opens only the reviewed description: past the guard, it refuses this one at the pull request
        await Assert.ThrowsAsync<ForgeUnavailableException>(async () => await PullRequests().OpenAsync(Delivery(Main, "4a0b0c0d", long4000), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Refuses_a_base_branch_or_a_repository_it_cannot_reach()
    {
        var develop = RepositoryBranch.Of(Forge.AzureDevOps, OrderApi, "develop");
        var unknown = RepositoryBranch.Of(Forge.AzureDevOps, "contoso/Payments/unknown-api", "main");

        Assert.Equal(develop, (await Assert.ThrowsAsync<ForgeRepositoryNotFoundException>(async () => await PullRequests().OpenAsync(Delivery(develop, "7f3a9c2e", Reviewed), TestContext.Current.CancellationToken))).Base);
        Assert.Equal(unknown, (await Assert.ThrowsAsync<ForgeRepositoryNotFoundException>(async () => await PullRequests().OpenAsync(Delivery(unknown, "7f3a9c2e", Reviewed), TestContext.Current.CancellationToken))).Base);
    }

    [Fact]
    public async Task An_Azure_DevOps_that_does_not_answer_is_unavailable()
    {
        var silent = AzureDevOpsAccess.Of(new Uri("http://localhost:1"), Timeout, Token(AzureDevOpsSimulation.WriteToken, "pat"));

        await Assert.ThrowsAsync<RepositoryUnavailableException>(
            () => silent.Contracts.ContractAtAsync(ContractLocation.Of(Forge.AzureDevOps, OrderApi, "main", "openapi.yaml"), TestContext.Current.CancellationToken).AsTask());
        await Assert.ThrowsAsync<ForgeUnavailableException>(async () => await silent.PullRequests.OpenAsync(Delivery(Main, "7f3a9c2e", Reviewed), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task An_unknown_token_is_unavailable_to_read_names_the_missing_right_to_write_and_is_never_shown()
    {
        var unknown = Token("not-a-known-token", "pat");

        var refusal = await Assert.ThrowsAsync<RepositoryUnavailableException>(() => AzureDevOpsAccess.Of(Simulation.Url(infrastructure), Timeout, unknown).Contracts
            .ContractAtAsync(ContractLocation.Of(Forge.AzureDevOps, OrderApi, "main", "openapi.yaml"), TestContext.Current.CancellationToken).AsTask());

        Assert.DoesNotContain("not-a-known-token", refusal.InnerException?.Message ?? "null", StringComparison.Ordinal);
        Assert.DoesNotContain("not-a-known-token", unknown.ToString(), StringComparison.Ordinal);
        Assert.Equal(CodeWrite, (await Assert.ThrowsAsync<ForgePermissionMissingException>(async () => await AzureDevOpsAccess.Of(Simulation.Url(infrastructure), Timeout, unknown).PullRequests.OpenAsync(Delivery(Main, "7f3a9c2e", Reviewed), TestContext.Current.CancellationToken))).Permission);
    }

    [Fact]
    public async Task Without_an_Azure_DevOps_token_nothing_is_reachable()
    {
        var none = AzureDevOpsAccess.None();

        Assert.Equal(Forge.AzureDevOps, (await Assert.ThrowsAsync<RepositoryUnavailableException>(
            () => none.Contracts.ContractAtAsync(ContractLocation.Of(Forge.AzureDevOps, OrderApi, "main", "openapi.yaml"), TestContext.Current.CancellationToken).AsTask())).Forge);
        Assert.Equal(Forge.AzureDevOps, (await Assert.ThrowsAsync<ForgeUnavailableException>(async () => await none.PullRequests.OpenAsync(Delivery(Main, "7f3a9c2e", Reviewed), TestContext.Current.CancellationToken))).Forge);
    }

    [Fact]
    public async Task Opens_the_pull_request_pinned_by_its_id_and_the_commit_Foundry_pushed() =>
        Assert.Equal(new PullRequestPin("42", new MergeCommit(Pushed)), (await PullRequests().OpenAsync(Delivery(Main, "7f3a9c2e", Reviewed), TestContext.Current.CancellationToken)).Pin);

    [Fact]
    public async Task Reads_a_ready_pull_request_by_its_id_then_completes_it_with_the_commit_Foundry_pushed_without_bypassing_policies()
    {
        var merges = Merges();
        var pullRequest = Pinned(Main, "42", Pushed);

        Assert.Equal(new ForgePullRequestStatus("42", Pushed, MergeReadiness.Ready, "succeeded"), await merges.StatusOfAsync(pullRequest, TestContext.Current.CancellationToken));
        Assert.Equal(new ForgeMergeResult(ForgeMergeOutcome.Merged, "9f8e7d6c5b4a39281706f5e4d3c2b1a098765432"), await merges.MergeAsync(pullRequest, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Tells_a_pull_request_whose_policies_run_is_in_conflict_abandoned_or_completed_already()
    {
        var merges = Merges();

        Assert.Equal(MergeReadiness.Waiting, (await merges.StatusOfAsync(Pinned(Main, "18", Pushed), TestContext.Current.CancellationToken)).Readiness);
        Assert.Equal(new ForgePullRequestStatus("19", Pushed, MergeReadiness.Blocked, "conflicts"), await merges.StatusOfAsync(Pinned(Main, "19", Pushed), TestContext.Current.CancellationToken));
        Assert.Equal(new ForgePullRequestStatus("23", Pushed, MergeReadiness.Closed, "abandoned"), await merges.StatusOfAsync(Pinned(Main, "23", Pushed), TestContext.Current.CancellationToken));
        Assert.Equal(new ForgePullRequestStatus("24", Pushed, MergeReadiness.Merged, "9f8e7d6c5b4a39281706f5e4d3c2b1a098765432"), await merges.StatusOfAsync(Pinned(Main, "24", Pushed), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Tells_a_pull_request_whose_target_is_no_longer_the_branch_Foundry_opened_it_on_retargeted()
    {
        var merges = Merges();

        Assert.Equal(new ForgePullRequestStatus("26", Pushed, MergeReadiness.Retargeted, "release/1.x"), await merges.StatusOfAsync(Pinned(Main, "26", Pushed), TestContext.Current.CancellationToken));
        Assert.Equal(new ForgePullRequestStatus("42", Pushed, MergeReadiness.Retargeted, "main"),
            await merges.StatusOfAsync(Pinned(RepositoryBranch.Of(Forge.AzureDevOps, OrderApi, "release/1.x"), "42", Pushed), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Reads_the_commit_pushed_on_the_branch_after_Foundrys_as_its_head() =>
        Assert.Equal("c3d4e5f6a7b8c9d0e1f2a3b4c5d6e7f8a9b0c1d2", (await Merges().StatusOfAsync(Pinned(Main, "22", Pushed), TestContext.Current.CancellationToken)).Head);

    [Fact]
    public async Task A_completion_Azure_DevOps_refuses_or_whose_source_moved_is_not_merged()
    {
        var merges = Merges();

        Assert.Equal(new ForgeMergeResult(ForgeMergeOutcome.Refused, "TF401027: You need the Git PullRequestBypassPolicy permission to perform this action."),
            await merges.MergeAsync(Pinned(Main, "20", Pushed), TestContext.Current.CancellationToken));
        Assert.Equal(ForgeMergeOutcome.Moved, (await merges.MergeAsync(Pinned(Main, "21", Pushed), TestContext.Current.CancellationToken)).Outcome);
    }

    [Fact]
    public async Task A_completion_Azure_DevOps_leaves_active_is_pending_not_merged() =>
        Assert.Equal(new ForgeMergeResult(ForgeMergeOutcome.Pending, "active"), await Merges().MergeAsync(Pinned(Main, "25", Pushed), TestContext.Current.CancellationToken));

    [Fact]
    public async Task A_completion_of_another_head_than_the_commit_Foundry_pushed_is_never_accepted() =>
        Assert.Equal(ForgeMergeOutcome.Refused, (await Merges().MergeAsync(Pinned(Main, "42", "0000000000000000000000000000000000000000"), TestContext.Current.CancellationToken)).Outcome);

    [Fact]
    public async Task Reads_no_pull_request_with_a_token_that_may_not_read_them_nor_of_a_repository_it_cannot_reach()
    {
        var unknown = RepositoryBranch.Of(Forge.AzureDevOps, "contoso/Payments/unknown-api", "main");

        Assert.Equal(CodeWrite, (await Assert.ThrowsAsync<ForgePermissionMissingException>(async () => await Access(AzureDevOpsSimulation.ReadToken, "pat").Merges.StatusOfAsync(Pinned(Main, "42", Pushed), TestContext.Current.CancellationToken))).Permission);
        await Assert.ThrowsAsync<ForgeRepositoryNotFoundException>(async () => await Merges().StatusOfAsync(Pinned(unknown, "42", Pushed), TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<ForgeUnavailableException>(async () => await AzureDevOpsAccess.None().Merges.StatusOfAsync(Pinned(Main, "42", Pushed), TestContext.Current.CancellationToken));
    }

    [Theory]
    [InlineData(AzureDevOpsSimulation.BearerToken, "bearer", "5b1d0e7a")]
    [InlineData(AzureDevOpsSimulation.CodeToken, "pat", "6c7d8e9f")]
    public async Task Opens_asynchronously_the_pull_request_with_a_bearer_token_or_a_PAT_that_may_not_evaluate_its_rights(string token, string kind, string proposal)
    {
        var opened = await Access(token, kind).PullRequests.OpenAsync(Delivery(Main, proposal, Reviewed), TestContext.Current.CancellationToken);

        Assert.Equal(new BranchName("foundry/order-api-1.3-" + proposal), opened.Branch);
    }

    [Fact]
    public async Task Opens_asynchronously_the_pull_request_pinned_by_its_id_editing_a_file_the_base_holds_and_adding_the_others()
    {
        var contract = new ProposedFile("openapi.yaml", "openapi: 3.0.3\n");

        var opened = await PullRequests().OpenAsync(Delivery(Main, "3c4d5e6f", Reviewed, [ExamplesFile, contract]), TestContext.Current.CancellationToken);
        var pinned = await PullRequests().OpenAsync(Delivery(Main, "7f3a9c2e", Reviewed), TestContext.Current.CancellationToken);

        Assert.Equal(new BranchName("foundry/order-api-1.3-3c4d5e6f"), opened.Branch);
        Assert.Equal(new PullRequestPin("42", new MergeCommit(Pushed)), pinned.Pin);
    }

    [Fact]
    public async Task Opens_asynchronously_the_pull_request_of_a_team_folder_change_on_a_base_holding_the_file_as_read()
    {
        var token = TestContext.Current.CancellationToken;
        var current = await File.ReadAllTextAsync(Path.Combine(TeamFolder, "config.yaml"), token);
        var file = new RevisedFile(new DocumentPath(".foundry/config.yaml"),
            new FileRevision(current, current.Replace("confidenceThreshold: 0.80", "confidenceThreshold: 0.90", StringComparison.Ordinal)));

        var opened = await PullRequests().OpenAsync(global::Foundry.Domain.Proposal.PullRequestDelivery.Of(Main, file, TeamFolderChange), token);

        Assert.Equal(new Uri("https://dev.azure.com/contoso/Payments/_git/order-api/pullrequest/42"), opened.Address);
        Assert.Equal(file.Branch(), opened.Branch);
    }

    [Fact]
    public async Task Refuses_asynchronously_a_team_folder_change_whose_file_the_base_holds_otherwise_before_any_write()
    {
        var token = TestContext.Current.CancellationToken;
        var current = await File.ReadAllTextAsync(Path.Combine(TeamFolder, "dictionaries", "pastry-names.csv"), token);
        var file = new RevisedFile(new DocumentPath(".foundry/dictionaries/pastry-names.csv"), new FileRevision(current, current + "Paris-Brest\n"));
        var before = await Simulation.SettledCallsAsync(infrastructure);

        var refusal = await Assert.ThrowsAsync<TeamFolderOutdatedException>(async () =>
            await PullRequests().OpenAsync(global::Foundry.Domain.Proposal.PullRequestDelivery.Of(Main, file, TeamFolderChange), token));

        Assert.Equal(".foundry/dictionaries/pastry-names.csv", refusal.Path);
        Assert.Equal(before + 4, await Simulation.SettledCallsAsync(infrastructure));
    }

    [Theory]
    [InlineData("taken", 4)]
    [InlineData("raced", 6)]
    public async Task Refuses_asynchronously_a_branch_that_exists_or_is_created_meanwhile_without_pushing_nor_touching_it(string proposal, long calls)
    {
        var before = await Simulation.SettledCallsAsync(infrastructure);

        var refusal = await Assert.ThrowsAsync<PullRequestBranchExistsException>(async () =>
            await PullRequests().OpenAsync(Delivery(Main, proposal, Reviewed), TestContext.Current.CancellationToken));

        Assert.Equal(new BranchName("foundry/order-api-1.3-" + proposal), refusal.Branch);
        Assert.Equal(before + calls, await Simulation.SettledCallsAsync(infrastructure));
    }

    [Fact]
    public async Task Tells_asynchronously_a_branch_the_policies_refuse_and_deletes_the_branch_it_created_when_the_push_is_refused()
    {
        var token = TestContext.Current.CancellationToken;
        var before = await Simulation.SettledCallsAsync(infrastructure);
        var log = new RecordedForgeLog();

        var guarded = await Assert.ThrowsAsync<ForgeRulesRefusedException>(async () => await PullRequests().OpenAsync(Delivery(Main, "guarded", Reviewed), token));
        Assert.Equal(before + 6, await Simulation.SettledCallsAsync(infrastructure));
        await Assert.ThrowsAsync<ForgeRulesRefusedException>(async () => await PullRequests(log).OpenAsync(Delivery(Main, "blocked", Reviewed), token));

        Assert.Equal(new BranchName("foundry/order-api-1.3-guarded"), guarded.Branch);
        Assert.Equal(before + 14, await Simulation.SettledCallsAsync(infrastructure));
        Assert.Empty(log.Records);
    }

    [Fact]
    public async Task Leaves_asynchronously_a_branch_moved_by_another_client_and_one_it_could_not_delete_and_says_so()
    {
        var token = TestContext.Current.CancellationToken;
        var moved = new RecordedForgeLog();
        var vanished = new RecordedForgeLog();

        await Assert.ThrowsAsync<PullRequestBranchExistsException>(async () => await PullRequests(moved).OpenAsync(Delivery(Main, "moved", Reviewed), token));
        await Assert.ThrowsAsync<PullRequestRefusedException>(async () => await PullRequests(vanished).OpenAsync(Delivery(Main, "vanished", Reviewed), token));

        Assert.Contains("foundry/order-api-1.3-moved", Assert.Single(moved.Records).Message, StringComparison.Ordinal);
        var record = Assert.Single(vanished.Records);
        Assert.Equal("WARNING", record.Level);
        Assert.Contains("staleOldObjectId", record.Message, StringComparison.Ordinal);
        Assert.DoesNotContain(AzureDevOpsSimulation.WriteToken, record.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Deletes_asynchronously_the_branch_of_a_pull_request_Azure_DevOps_does_not_open()
    {
        var before = await Simulation.SettledCallsAsync(infrastructure);

        var refusal = await Assert.ThrowsAsync<PullRequestRefusedException>(async () =>
            await PullRequests().OpenAsync(Delivery(Main, "unopened", Reviewed), TestContext.Current.CancellationToken));

        Assert.Equal(new BranchName("foundry/order-api-1.3-unopened"), refusal.Branch);
        Assert.Equal(before + 9, await Simulation.SettledCallsAsync(infrastructure));
    }

    [Fact]
    public async Task Sends_asynchronously_no_push_nor_pull_request_the_simulated_Azure_DevOps_does_not_expect()
    {
        var token = TestContext.Current.CancellationToken;
        var otherTitle = new PullRequestText("foundry: other title", "Exemples relus par Karim.");
        var long4000 = new PullRequestText("foundry: examples for Order API 1.3", new string('x', 4000));

        await Assert.ThrowsAsync<ForgeUnavailableException>(async () => await PullRequests().OpenAsync(Delivery(Main, "1a2b3c4d", otherTitle), token));
        await Assert.ThrowsAsync<ForgeUnavailableException>(async () => await PullRequests().OpenAsync(Delivery(Main, "4a0b0c0d", long4000), token));
    }

    [Fact]
    public async Task Names_asynchronously_the_missing_right_of_a_token_that_may_neither_evaluate_nor_write_or_that_is_expired()
    {
        var token = TestContext.Current.CancellationToken;
        var before = await Simulation.SettledCallsAsync(infrastructure);

        var refusal = await Assert.ThrowsAsync<ForgePermissionMissingException>(async () =>
            await Access(AzureDevOpsSimulation.ReadToken, "pat").PullRequests.OpenAsync(Delivery(Main, "9e8f7a6b", Reviewed), token));
        Assert.Equal(before + 6, await Simulation.SettledCallsAsync(infrastructure));
        var expired = await Assert.ThrowsAsync<ForgePermissionMissingException>(async () =>
            await Access(AzureDevOpsSimulation.ExpiredToken, "pat").PullRequests.OpenAsync(Delivery(Main, "2b3c4d5e", Reviewed), token));

        Assert.Equal(CodeWrite, refusal.Permission);
        Assert.Equal(CodeWrite, expired.Permission);
        Assert.Equal(before + 7, await Simulation.SettledCallsAsync(infrastructure));
    }

    [Fact]
    public async Task Refuses_asynchronously_a_description_Azure_DevOps_does_not_keep_a_repository_of_another_forge_and_one_it_cannot_reach()
    {
        var token = TestContext.Current.CancellationToken;
        var before = await Simulation.SettledCallsAsync(infrastructure);
        var long4001 = new PullRequestText("foundry: examples for Order API 1.3", new string('x', 4001));
        var develop = RepositoryBranch.Of(Forge.AzureDevOps, OrderApi, "develop");
        var unknown = RepositoryBranch.Of(Forge.AzureDevOps, "contoso/Payments/unknown-api", "main");

        Assert.Equal(4000, (await Assert.ThrowsAsync<PullRequestBodyTooLongException>(async () => await PullRequests().OpenAsync(Delivery(Main, "7f3a9c2e", long4001), token))).Limit);
        await Assert.ThrowsAsync<ForgeRepositoryNotFoundException>(async () =>
            await PullRequests().OpenAsync(Delivery(RepositoryBranch.Of(Forge.GitHub, "payments/order-api", "main"), "7f3a9c2e", Reviewed), token));
        Assert.Equal(before, await Simulation.SettledCallsAsync(infrastructure));
        Assert.Equal(develop, (await Assert.ThrowsAsync<ForgeRepositoryNotFoundException>(async () => await PullRequests().OpenAsync(Delivery(develop, "7f3a9c2e", Reviewed), token))).Base);
        Assert.Equal(unknown, (await Assert.ThrowsAsync<ForgeRepositoryNotFoundException>(async () => await PullRequests().OpenAsync(Delivery(unknown, "7f3a9c2e", Reviewed), token))).Base);
    }

    [Fact]
    public async Task An_Azure_DevOps_that_does_not_answer_is_unavailable_asynchronously_and_without_a_token_nothing_is_opened_nor_merged()
    {
        var token = TestContext.Current.CancellationToken;
        var silent = AzureDevOpsAccess.Of(new Uri("http://localhost:1"), Timeout, Token(AzureDevOpsSimulation.WriteToken, "pat"));

        await Assert.ThrowsAsync<ForgeUnavailableException>(async () => await silent.PullRequests.OpenAsync(Delivery(Main, "7f3a9c2e", Reviewed), token));
        await Assert.ThrowsAsync<ForgeUnavailableException>(async () => await silent.Merges.StatusOfAsync(Pinned(Main, "42", Pushed), token));
        await Assert.ThrowsAsync<ForgeUnavailableException>(async () => await AzureDevOpsAccess.None().PullRequests.OpenAsync(Delivery(Main, "7f3a9c2e", Reviewed), token));
        await Assert.ThrowsAsync<ForgeUnavailableException>(async () => await AzureDevOpsAccess.None().Merges.MergeAsync(Pinned(Main, "42", Pushed), token));
    }

    [Fact]
    public async Task Reads_asynchronously_a_ready_pull_request_by_its_id_then_completes_it_with_the_commit_Foundry_pushed()
    {
        var token = TestContext.Current.CancellationToken;
        var merges = Merges();
        var pullRequest = Pinned(Main, "42", Pushed);

        Assert.Equal(new ForgePullRequestStatus("42", Pushed, MergeReadiness.Ready, "succeeded"), await merges.StatusOfAsync(pullRequest, token));
        Assert.Equal(new ForgeMergeResult(ForgeMergeOutcome.Merged, "9f8e7d6c5b4a39281706f5e4d3c2b1a098765432"), await merges.MergeAsync(pullRequest, token));
    }

    [Fact]
    public async Task Tells_asynchronously_a_pull_request_whose_policies_run_is_in_conflict_abandoned_completed_already_or_retargeted()
    {
        var token = TestContext.Current.CancellationToken;
        var merges = Merges();

        Assert.Equal(MergeReadiness.Waiting, (await merges.StatusOfAsync(Pinned(Main, "18", Pushed), token)).Readiness);
        Assert.Equal(new ForgePullRequestStatus("19", Pushed, MergeReadiness.Blocked, "conflicts"), await merges.StatusOfAsync(Pinned(Main, "19", Pushed), token));
        Assert.Equal(new ForgePullRequestStatus("23", Pushed, MergeReadiness.Closed, "abandoned"), await merges.StatusOfAsync(Pinned(Main, "23", Pushed), token));
        Assert.Equal(new ForgePullRequestStatus("24", Pushed, MergeReadiness.Merged, "9f8e7d6c5b4a39281706f5e4d3c2b1a098765432"), await merges.StatusOfAsync(Pinned(Main, "24", Pushed), token));
        Assert.Equal(new ForgePullRequestStatus("26", Pushed, MergeReadiness.Retargeted, "release/1.x"), await merges.StatusOfAsync(Pinned(Main, "26", Pushed), token));
        Assert.Equal("c3d4e5f6a7b8c9d0e1f2a3b4c5d6e7f8a9b0c1d2", (await merges.StatusOfAsync(Pinned(Main, "22", Pushed), token)).Head);
    }

    [Fact]
    public async Task A_completion_Azure_DevOps_refuses_leaves_active_or_whose_source_moved_is_not_merged_asynchronously()
    {
        var token = TestContext.Current.CancellationToken;
        var merges = Merges();

        Assert.Equal(new ForgeMergeResult(ForgeMergeOutcome.Refused, "TF401027: You need the Git PullRequestBypassPolicy permission to perform this action."),
            await merges.MergeAsync(Pinned(Main, "20", Pushed), token));
        Assert.Equal(ForgeMergeOutcome.Moved, (await merges.MergeAsync(Pinned(Main, "21", Pushed), token)).Outcome);
        Assert.Equal(new ForgeMergeResult(ForgeMergeOutcome.Pending, "active"), await merges.MergeAsync(Pinned(Main, "25", Pushed), token));
    }

    [Fact]
    public async Task Reads_asynchronously_no_pull_request_with_a_token_that_may_not_read_them_nor_of_a_repository_it_cannot_reach()
    {
        var token = TestContext.Current.CancellationToken;
        var unknown = RepositoryBranch.Of(Forge.AzureDevOps, "contoso/Payments/unknown-api", "main");

        Assert.Equal(CodeWrite, (await Assert.ThrowsAsync<ForgePermissionMissingException>(
            async () => await Access(AzureDevOpsSimulation.ReadToken, "pat").Merges.StatusOfAsync(Pinned(Main, "42", Pushed), token))).Permission);
        await Assert.ThrowsAsync<ForgeRepositoryNotFoundException>(async () => await Merges().StatusOfAsync(Pinned(unknown, "42", Pushed), token));
        await Assert.ThrowsAsync<ForgeRepositoryNotFoundException>(async () =>
            await Merges().MergeAsync(Pinned(RepositoryBranch.Of(Forge.GitHub, "payments/order-api", "main"), "42", Pushed), token));
    }

    private IRepositoryContractsGateway Contracts() => Access(AzureDevOpsSimulation.WriteToken, "pat").Contracts;

    private IPullRequestForgeGateway PullRequests() => Access(AzureDevOpsSimulation.WriteToken, "pat").PullRequests;

    private IPullRequestForgeGateway PullRequests(RecordedForgeLog log) =>
        AzureDevOpsAccess.Of(Simulation.Url(infrastructure), Timeout, Token(AzureDevOpsSimulation.WriteToken, "pat"), log).PullRequests;

    private IPullRequestMergesGateway Merges() => Access(AzureDevOpsSimulation.WriteToken, "pat").Merges;

    private static PullRequestLocation Pinned(RepositoryBranch @base, string number, string head) =>
        new(new PullRequestBranches(@base, new BranchName("foundry/order-api-1.3-7f3a9c2e")),
            new Uri("https://dev.azure.com/contoso/Payments/_git/order-api/pullrequest/" + number),
            new PullRequestPin(number, new MergeCommit(head)));

    private AzureDevOpsAccess Access(string token, string kind) => AzureDevOpsAccess.Of(Simulation.Url(infrastructure), Timeout, Token(token, kind));

    private static AzureDevOpsToken Token(string token, string kind) => AzureDevOpsToken.FromFile(AzureDevOpsSimulation.TokenFile(token), kind);

    /// <summary>The replay of order-api at this version, from its branch onto main: one example written, one left out (FR-302).</summary>
    private static global::Foundry.Domain.Proposal.PullRequestDelivery Replay(string version) => new(
        new PullRequestBranches(Main, new BranchName("foundry/replay/order-api-" + version)),
        new PullRequestChange(
            CommitFiles.Of(new ProposedFiles([new ProposedFile($"examples/order-api-{version}.examples.yaml",
                $"apiVersion: mocks.microcks.io/v1alpha1\nkind: APIExamples\nmetadata:\n  name: order-api\n  version: '{version}'\n")])),
            new PullRequestText(
                $"Replay order-api {version}",
                $"1 verified example of order-api 1.3 replayed for {version}.\n\n1 example of removed operations, not replayed.")));

    private static global::Foundry.Domain.Proposal.PullRequestDelivery Delivery(RepositoryBranch @base, string proposal, PullRequestText text) =>
        Delivery(@base, proposal, text, [ExamplesFile]);

    private static global::Foundry.Domain.Proposal.PullRequestDelivery Delivery(RepositoryBranch @base, string proposal, PullRequestText text, IReadOnlyList<ProposedFile> files)
    {
        var content = new ProposedContent(
            new ProposalSubject(ApiIdentity.Of("Order API", "1.3"), new FileStem("order-api-1.3")),
            new ProposedFiles(files), new CoverageReport([]));
        return global::Foundry.Domain.Proposal.PullRequestDelivery.Of(@base, new ProposalId(proposal), new ApprovedSnapshot(new DeliveryContent(content, text)));
    }
}
