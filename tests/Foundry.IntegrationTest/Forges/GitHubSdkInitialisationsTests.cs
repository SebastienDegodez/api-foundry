using Foundry.Application.ClientGeneration;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Forges;
using Foundry.Infrastructure.GitHub;
using Foundry.IntegrationTest.Containers;

namespace Foundry.IntegrationTest.Forges;

/// <summary>
/// The initialisation of an SDK repository on GitHub as the GitHub App (EP-007), against GitHub simulated by a real Microcks
/// in a container (<see cref="GitHubSimulation"/>, PRD §11 Tests), whose dispatchers check every write: one read of a
/// repository with a token limited to it and to <c>contents: read</c> and <c>pull_requests: read</c>, the manifest of its
/// default branch, else the pull request open from the branch of the initialisation; nothing where the App is not installed;
/// the pull request opened with a token limited to <c>contents</c>, <c>pull_requests</c> and <c>workflows</c> in writing, as
/// one tree on the head of the default branch, one commit titled as the pull request, the branch on it and the pull request
/// onto the default branch. A repository without a commit gets a README of one line first; a branch already open in a pull
/// request, which another click opened meanwhile, stops the writes; a branch left from a pull request closed without a merge
/// is moved. The address of a repository is its page on GitHub, or on a GitHub Enterprise Server.
/// </summary>
[Collection(SharedInfrastructure.MicrocksCollection)]
public sealed class GitHubSdkInitialisationsTests(SharedInfrastructure infrastructure) : IClassFixture<StartedContainers>
{
    private const string Title = "Initialiser le SDK .NET d'acme-payments 2.3.0";
    private const string Manifest = ".foundry/manifest.json";
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);
    private static readonly BranchName Branch = new("foundry/init-sdk-dotnet");
    private static readonly BranchName Regeneration = new("foundry/regenerate-sdk-dotnet");

    [Fact]
    public async Task The_manifest_of_a_repository_whose_initialisation_is_merged_is_read_on_its_default_branch()
    {
        var reading = await Forge().ReadAsync(Named("acme-payments-sdk-filled"), Manifest, Branch, TestContext.Current.CancellationToken);

        Assert.Contains("\"contract\": \"2.3.0\"", reading!.Manifest, StringComparison.Ordinal);
        Assert.Null(reading.OpenPullRequest);
    }

    [Fact]
    public async Task The_regeneration_in_review_is_the_pull_request_open_from_its_branch_with_the_manifest_of_that_branch()
    {
        var regeneration = await Forge().RegenerationAsync(Named("acme-payments-sdk-filled"), Manifest, Regeneration, TestContext.Current.CancellationToken);

        Assert.Equal(new Uri("https://github.com/payments-team/acme-payments-sdk-filled/pull/7"), regeneration!.PullRequest);
        Assert.Contains("\"contract\": \"2.4.0\"", regeneration.Manifest, StringComparison.Ordinal);
    }

    [Fact]
    public async Task No_regeneration_is_in_review_while_no_pull_request_is_open_from_its_branch() =>
        Assert.Null(await Forge().RegenerationAsync(Named("acme-payments-sdk-dotnet"), Manifest, Regeneration, TestContext.Current.CancellationToken));

    [Fact]
    public async Task A_repository_not_initialised_has_no_manifest_and_no_pull_request_open() =>
        Assert.Equal(new SdkRepositoryReading(null, null), await Forge().ReadAsync(Named("acme-payments-sdk-dotnet"), Manifest, Branch, TestContext.Current.CancellationToken));

    [Fact]
    public async Task The_pull_request_open_from_the_branch_of_the_initialisation_is_found() =>
        Assert.Equal(new SdkRepositoryReading(null, new Uri("https://github.com/payments-team/acme-payments-sdk-empty/pull/1")),
            await Forge().ReadAsync(Named("acme-payments-sdk-empty"), Manifest, Branch, TestContext.Current.CancellationToken));

    [Fact]
    public async Task A_repository_the_App_is_not_installed_on_is_not_read() =>
        Assert.Null(await Forge().ReadAsync(new RepositoryName(Domain.SharedKernel.Forge.GitHub, "payments/unknown-api"), Manifest, Branch, TestContext.Current.CancellationToken));

    [Fact]
    public async Task The_pull_request_of_the_first_code_is_opened_on_the_head_of_the_default_branch() =>
        await Forge().OpenAsync(Named("acme-payments-sdk-dotnet"), PullRequest(), TestContext.Current.CancellationToken);

    // The simulation holds no move of the branch and no pull request for acme-payments-sdk-empty: either write fails the test.
    [Fact]
    public async Task A_repository_without_a_commit_gets_its_README_first_and_a_branch_open_in_a_pull_request_stops_the_writes() =>
        await Forge().OpenAsync(Named("acme-payments-sdk-empty"), PullRequest(), TestContext.Current.CancellationToken);

    [Fact]
    public async Task A_branch_left_from_a_pull_request_closed_without_a_merge_is_moved_onto_the_new_commit() =>
        await Forge().OpenAsync(Named("acme-payments-sdk-left"), PullRequest(), TestContext.Current.CancellationToken);

    [Fact]
    public async Task A_repository_the_App_is_not_installed_on_is_refused() =>
        Assert.Equal(new RepositoryName(Domain.SharedKernel.Forge.GitHub, "payments/unknown-api"), (await Assert.ThrowsAsync<SdkRepositoryNotReachableException>(
            () => Forge().OpenAsync(new RepositoryName(Domain.SharedKernel.Forge.GitHub, "payments/unknown-api"), PullRequest(), TestContext.Current.CancellationToken))).Repository);

    [Fact]
    public async Task A_GitHub_that_does_not_answer_is_read_and_written_as_unavailable()
    {
        var unreachable = GitHubAccess.Of(new Uri("http://127.0.0.1:9"), Timeout, GitHubAppKey.FromFile(GitHubSimulation.AppId, GitHubAppKeys.Pkcs1File())).SdkInitialisations!;

        var refused = await Assert.ThrowsAsync<SdkRepositoryForgeUnavailableException>(
            () => unreachable.OpenAsync(Named("acme-payments-sdk-dotnet"), PullRequest(), TestContext.Current.CancellationToken));
        var unread = await Assert.ThrowsAsync<SdkRepositoryForgeUnavailableException>(
            () => unreachable.ReadAsync(Named("acme-payments-sdk-dotnet"), Manifest, Branch, TestContext.Current.CancellationToken));

        Assert.Equal((Domain.SharedKernel.Forge.GitHub, Domain.SharedKernel.Forge.GitHub), (refused.Forge, unread.Forge));
    }

    [Theory]
    [InlineData("https://api.github.com", "https://github.com/")]
    [InlineData("https://ghe.acme.internal/api/v3", "https://ghe.acme.internal/")]
    [InlineData("https://ghe.acme.internal/api/v3/", "https://ghe.acme.internal/")]
    [InlineData("http://localhost:8585/rest/GitHub/1.1.4", "https://github.com/")]
    public void The_web_address_of_GitHub_is_public_GitHub_or_the_host_of_a_GitHub_Enterprise_Server(string api, string web) =>
        Assert.Equal(new Uri(web), GitHubAccess.WebOf(new Uri(api)));

    private static SdkPullRequest PullRequest() => new(Branch, Title, "Premier code du SDK .NET.",
    [
        new SdkFile(".foundry/manifest.json", "{\"api\": \"acme-payments\"}\n"),
        new SdkFile(".github/workflows/ci.yml", "name: CI\n"),
        new SdkFile("src/AcmePayments.Client/Generated/kiota-lock.json", "{}\n"),
    ], _ => throw new NotSupportedException("GitHub runs no pipeline before the pull request"));

    private static RepositoryName Named(string repository) => new(Domain.SharedKernel.Forge.GitHub, "payments-team/" + repository);

    private ISdkRepositoryForge Forge() =>
        GitHubAccess.Of(GitHubSimulation.Simulation.Url(infrastructure), Timeout, GitHubAppKey.FromFile(GitHubSimulation.AppId, GitHubAppKeys.Pkcs1File())).SdkInitialisations!;
}
