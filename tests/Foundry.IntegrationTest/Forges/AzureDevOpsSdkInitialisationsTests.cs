using Foundry.Application.ClientGeneration;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.AzureDevOps;
using Foundry.Infrastructure.Forges;
using Foundry.IntegrationTest.Containers;

namespace Foundry.IntegrationTest.Forges;

/// <summary>
/// The initialisation of an SDK repository on Azure DevOps (EP-007), against Azure DevOps simulated by a real Microcks in a
/// container (<see cref="AzureDevOpsSimulation"/>, PRD §11 Tests), whose dispatchers check every write: the branch at the head of
/// the default branch, one push of one commit titled as the pull request, the pipeline of <c>azure-pipelines.yml</c> found or
/// created then run on that branch, the one of <c>azure-pipelines-regenerate.yml</c> found or created without a run, and the pull request last. The number of calls says which writes were made: none after the
/// one that failed, so the repository stays to initialise and the next click starts again from the branch.
/// </summary>
[Collection(SharedInfrastructure.MicrocksCollection)]
public sealed class AzureDevOpsSdkInitialisationsTests(SharedInfrastructure infrastructure) : IClassFixture<StartedContainers>
{
    private const string Title = "Initialiser le SDK .NET d'acme-payments 2.3.0";
    private const string Manifest = ".foundry/manifest.json";
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);
    private static readonly BranchName Branch = new("foundry/init-sdk-dotnet");
    private static readonly BranchName Regeneration = new("foundry/regenerate-sdk-dotnet");

    [Fact]
    public async Task The_manifest_of_a_repository_whose_initialisation_is_merged_is_read_on_its_default_branch()
    {
        var reading = await Read("acme-payments-sdk-filled");

        Assert.Contains("\"contract\": \"2.3.0\"", reading!.Manifest, StringComparison.Ordinal);
        Assert.Null(reading.OpenPullRequest);
    }

    // Two are active from the branch, one for each target: the pipeline updates the one to the default branch, listed second here.
    [Fact]
    public async Task The_regeneration_in_review_is_the_pull_request_open_from_its_branch_with_the_manifest_of_that_branch()
    {
        var regeneration = await Forge().RegenerationAsync(Named("acme-payments-sdk-filled"), Manifest, Regeneration, TestContext.Current.CancellationToken);

        Assert.Equal(new Uri("https://dev.azure.com/contoso/Payments/_git/acme-payments-sdk-filled/pullrequest/8"), regeneration!.PullRequest);
        Assert.Contains("\"contract\": \"2.4.0\"", regeneration.Manifest, StringComparison.Ordinal);
    }

    // A fork may open one from a branch of the same name: it is not the pipeline's.
    [Fact]
    public async Task No_regeneration_is_in_review_while_no_pull_request_is_open_from_its_branch() =>
        Assert.Null(await Forge().RegenerationAsync(Named("acme-payments-sdk-dotnet"), Manifest, Regeneration, TestContext.Current.CancellationToken));

    [Fact]
    public async Task A_repository_not_initialised_has_no_manifest_and_no_pull_request_open() =>
        Assert.Equal(new SdkRepositoryReading(null, null), await Read("acme-payments-sdk-dotnet"));

    [Fact]
    public async Task The_pull_request_open_from_the_branch_of_the_initialisation_is_found() =>
        Assert.Equal(new SdkRepositoryReading(null, new Uri("https://dev.azure.com/contoso/Payments/_git/acme-payments-sdk-open/pullrequest/7")), await Read("acme-payments-sdk-open"));

    [Fact]
    public async Task A_repository_the_identity_does_not_see_or_may_not_read_is_not_read()
    {
        Assert.Null(await Read("unknown-api"));
        Assert.Null(await Forge(AzureDevOpsSimulation.ExpiredToken).ReadAsync(Named("acme-payments-sdk-dotnet"), Manifest, Branch, TestContext.Current.CancellationToken));
    }

    // repository, branch absent, main, branch created, files held, push, pipeline absent, pipeline created, run, regeneration absent, regeneration created, pull request
    [Fact]
    public async Task The_first_code_is_pushed_its_pipeline_created_and_run_then_the_pull_request_opened() =>
        Assert.Equal(12, await CallsOfAsync(() => Open("acme-payments-sdk-dotnet")));

    // repository, branch absent, main absent, first commit, branch created, files held, push, pipeline found, run, regeneration found, pull request
    [Fact]
    public async Task A_repository_without_a_commit_gets_its_README_first() =>
        Assert.Equal(11, await CallsOfAsync(() => Open("acme-payments-sdk-empty")));

    // repository, branch, pull request active: no write
    [Fact]
    public async Task A_branch_open_in_a_pull_request_stops_the_writes() =>
        Assert.Equal(3, await CallsOfAsync(() => Open("acme-payments-sdk-open")));

    // repository, branch, no pull request, main, branch moved, files held, push, pipeline found, run, regeneration found, pull request
    [Fact]
    public async Task A_branch_left_from_an_earlier_try_is_moved_back_to_the_head_of_the_default_branch() =>
        Assert.Equal(11, await CallsOfAsync(() => Open("acme-payments-sdk-left")));

    // the same without a move: the branch is at the head of the default branch already
    [Fact]
    public async Task A_branch_already_at_the_head_of_the_default_branch_is_not_moved() =>
        Assert.Equal(10, await CallsOfAsync(() => Open("acme-payments-sdk-retried")));

    [Fact]
    public async Task A_pull_request_another_click_opened_meanwhile_is_the_one_kept() => await Open("acme-payments-sdk-raced");

    [Fact]
    public async Task A_branch_the_identity_may_not_create_names_the_right_to_write_the_code_and_nothing_is_pushed()
    {
        var calls = await CallsOfAsync(async () => Assert.Equal([AzureDevOpsRight.WriteCode], await MissingAsync("acme-payments-sdk-guarded")));

        // repository, branch absent, main, branch refused
        Assert.Equal(4, calls);
    }

    // The branch created, or its commit pushed, by another click meanwhile: nothing more is written.
    [Theory]
    [InlineData("acme-payments-sdk-moved", 4)]
    [InlineData("acme-payments-sdk-overtaken", 6)]
    public async Task A_branch_another_click_changes_meanwhile_stops_the_writes_and_says_so(string repository, int calls) =>
        Assert.Equal(calls, await CallsOfAsync(async () =>
            Assert.Equal(Named(repository), (await Assert.ThrowsAsync<SdkInitialisationOvertakenException>(() => Open(repository))).Repository)));

    // repository, branch absent, main, branch created, files held, push, pipeline absent, creation refused, pipeline found, run, regeneration found, pull request
    [Fact]
    public async Task A_pipeline_another_click_created_meanwhile_is_the_one_run() =>
        Assert.Equal(12, await CallsOfAsync(() => Open("acme-payments-sdk-twin")));

    // AC-02: without a pipeline that runs, no pull request is opened.
    [Theory]
    [InlineData("acme-payments-sdk-disabled", 8)]
    [InlineData("acme-payments-sdk-paused", 7)]
    [InlineData("acme-payments-sdk-read-only", 9)]
    public async Task A_pipeline_disabled_or_paused_or_whose_name_is_taken_opens_no_pull_request(string repository, int calls) =>
        Assert.Equal(calls, await CallsOfAsync(async () =>
            Assert.Equal(Named(repository), (await Assert.ThrowsAsync<SdkPipelineRefusedException>(() => Open(repository))).Repository)));

    [Theory]
    [InlineData("acme-payments-sdk-down")]
    [InlineData("acme-payments-sdk-gone")]
    public async Task A_failure_of_Azure_DevOps_to_run_the_pipeline_is_not_a_refusal_and_opens_no_pull_request(string repository) =>
        Assert.Equal(8, await CallsOfAsync(() => Assert.ThrowsAsync<SdkRepositoryForgeUnavailableException>(() => Open(repository))));

    [Fact]
    public async Task A_run_the_identity_may_not_queue_names_that_right() =>
        Assert.Equal([AzureDevOpsRight.RunBuild], await MissingAsync("acme-payments-sdk-unrun"));

    [Fact]
    public async Task A_pull_request_the_identity_may_not_open_names_that_right() =>
        Assert.Equal([AzureDevOpsRight.ContributeToPullRequests], await MissingAsync("acme-payments-sdk-unopened"));

    [Fact]
    public async Task A_repository_the_identity_does_not_see_is_refused() =>
        Assert.Equal(Named("unknown-api"), (await Assert.ThrowsAsync<SdkRepositoryNotReachableException>(() => Open("unknown-api"))).Repository);

    [Fact]
    public async Task An_Azure_DevOps_that_does_not_answer_is_read_and_written_as_unavailable()
    {
        var unreachable = Access(new Uri("http://127.0.0.1:9"), AzureDevOpsSimulation.WriteToken);

        var refused = await Assert.ThrowsAsync<SdkRepositoryForgeUnavailableException>(
            () => unreachable.OpenAsync(Named("acme-payments-sdk-dotnet"), PullRequest(), TestContext.Current.CancellationToken));
        var unread = await Assert.ThrowsAsync<SdkRepositoryForgeUnavailableException>(
            () => unreachable.ReadAsync(Named("acme-payments-sdk-dotnet"), Manifest, Branch, TestContext.Current.CancellationToken));

        Assert.Equal((Domain.SharedKernel.Forge.AzureDevOps, Domain.SharedKernel.Forge.AzureDevOps), (refused.Forge, unread.Forge));
    }

    private async Task<int> CallsOfAsync(Func<Task> exchange)
    {
        var before = await AzureDevOpsSimulation.Simulation.SettledCallsAsync(infrastructure);
        await exchange();
        return (int)(await AzureDevOpsSimulation.Simulation.SettledCallsAsync(infrastructure) - before);
    }

    private Task Open(string repository) => Forge().OpenAsync(Named(repository), PullRequest(), TestContext.Current.CancellationToken);

    private async Task<IReadOnlyList<string>> MissingAsync(string repository) =>
        (await Assert.ThrowsAsync<SdkRepositoryRightMissingException>(() => Open(repository))).Missing;

    private Task<SdkRepositoryReading?> Read(string repository) => Forge().ReadAsync(Named(repository), Manifest, Branch, TestContext.Current.CancellationToken);

    private static SdkPullRequest PullRequest() => new(Branch, Title, "Premier code du SDK .NET.",
    [
        new SdkFile("azure-pipelines.yml", "trigger: none\n"),
        new SdkFile("README.md", "# AcmePayments.Client\n"),
    ], run => " Son exécution : " + run);

    private static RepositoryName Named(string repository) => new(Domain.SharedKernel.Forge.AzureDevOps, "contoso/Payments/" + repository);

    private ISdkRepositoryForge Forge(string token = AzureDevOpsSimulation.WriteToken) => Access(AzureDevOpsSimulation.Simulation.Url(infrastructure), token);

    private static ISdkRepositoryForge Access(Uri url, string token) =>
        AzureDevOpsAccess.Of(url, Timeout, AzureDevOpsToken.FromFile(AzureDevOpsSimulation.TokenFile(token), "pat")).SdkInitialisations!;
}
