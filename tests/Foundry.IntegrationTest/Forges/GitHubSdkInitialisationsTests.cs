using Foundry.Application.ClientGeneration;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Forges;
using Foundry.Infrastructure.GitHub;
using Foundry.IntegrationTest.Containers;

namespace Foundry.IntegrationTest.Forges;

/// <summary>
/// The initialisation of an SDK repository on GitHub as the GitHub App (EP-007), against GitHub simulated by a real Microcks
/// in a container (<see cref="GitHubSimulation"/>, PRD §11 Tests), whose dispatchers check every write: the manifest of the
/// default branch read with a token limited to the repository and to <c>contents: read</c>, none before the initialisation is
/// merged; the pull request open from the branch of the initialisation; the pull request opened with a token limited to
/// <c>contents</c>, <c>pull_requests</c> and <c>workflows</c> in writing, as one tree on the head of the default branch, one
/// commit titled as the pull request, the branch on it and the pull request onto the default branch. A repository without a
/// commit gets a README of one line first; a branch left from a pull request closed without a merge is moved; a pull request
/// already open from the branch is left as it is.
/// </summary>
[Collection(SharedInfrastructure.MicrocksCollection)]
public sealed class GitHubSdkInitialisationsTests(SharedInfrastructure infrastructure) : IClassFixture<StartedContainers>
{
    private const string Title = "Initialiser le SDK .NET d'acme-payments 2.3.0";
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);
    private static readonly BranchName Branch = new("foundry/init-sdk-dotnet");

    [Fact]
    public async Task The_manifest_of_a_repository_whose_initialisation_is_merged_is_read_on_its_default_branch()
    {
        var manifest = await Forge().FileOnDefaultBranchAsync(Named("acme-payments-sdk-filled"), ".foundry/manifest.json", TestContext.Current.CancellationToken);

        Assert.Contains("\"contract\": \"2.3.0\"", manifest, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_repository_not_initialised_has_no_manifest() =>
        Assert.Null(await Forge().FileOnDefaultBranchAsync(Named("acme-payments-sdk-dotnet"), ".foundry/manifest.json", TestContext.Current.CancellationToken));

    [Fact]
    public async Task The_pull_request_open_from_the_branch_of_the_initialisation_is_found() =>
        Assert.Equal(new Uri("https://github.com/payments-team/acme-payments-sdk-empty/pull/1"),
            await Forge().OpenFromAsync(Named("acme-payments-sdk-empty"), Branch, TestContext.Current.CancellationToken));

    [Fact]
    public async Task No_pull_request_is_open_before_the_initialisation() =>
        Assert.Null(await Forge().OpenFromAsync(Named("acme-payments-sdk-dotnet"), Branch, TestContext.Current.CancellationToken));

    [Fact]
    public async Task A_repository_the_App_is_not_installed_on_is_read_as_not_initialised()
    {
        var unknown = new RepositoryName(Domain.SharedKernel.Forge.GitHub, "payments/unknown-api");

        Assert.Null(await Forge().FileOnDefaultBranchAsync(unknown, ".foundry/manifest.json", TestContext.Current.CancellationToken));
        Assert.Null(await Forge().OpenFromAsync(unknown, Branch, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task The_pull_request_of_the_first_code_is_opened_on_the_head_of_the_default_branch() =>
        await Forge().OpenAsync(Named("acme-payments-sdk-dotnet"), PullRequest(), TestContext.Current.CancellationToken);

    [Fact]
    public async Task A_repository_without_a_commit_gets_its_README_first_and_the_branch_left_is_moved_onto_the_new_commit() =>
        await Forge().OpenAsync(Named("acme-payments-sdk-empty"), PullRequest(), TestContext.Current.CancellationToken);

    [Fact]
    public async Task A_repository_the_App_is_not_installed_on_is_refused() =>
        Assert.Equal(new RepositoryName(Domain.SharedKernel.Forge.GitHub, "payments/unknown-api"), (await Assert.ThrowsAsync<SdkRepositoryNotReachableException>(
            () => Forge().OpenAsync(new RepositoryName(Domain.SharedKernel.Forge.GitHub, "payments/unknown-api"), PullRequest(), TestContext.Current.CancellationToken))).Repository);

    [Fact]
    public async Task A_GitHub_that_does_not_answer_opens_nothing()
    {
        var unreachable = GitHubAccess.Of(new Uri("http://127.0.0.1:9"), Timeout, GitHubAppKey.FromFile(GitHubSimulation.AppId, GitHubAppKeys.Pkcs1File())).SdkInitialisations!;

        var refused = await Assert.ThrowsAsync<SdkRepositoryForgeUnavailableException>(
            () => unreachable.OpenAsync(Named("acme-payments-sdk-dotnet"), PullRequest(), TestContext.Current.CancellationToken));

        Assert.Equal(Domain.SharedKernel.Forge.GitHub, refused.Forge);
    }

    private static SdkPullRequest PullRequest() => new(Branch, Title, "Premier code du SDK .NET.",
    [
        new SdkFile(".foundry/manifest.json", "{\"api\": \"acme-payments\"}\n"),
        new SdkFile(".github/workflows/ci.yml", "name: CI\n"),
        new SdkFile("src/AcmePayments.Client/Generated/kiota-lock.json", "{}\n"),
    ]);

    private static RepositoryName Named(string repository) => new(Domain.SharedKernel.Forge.GitHub, "payments-team/" + repository);

    private ISdkRepositoryForge Forge() =>
        GitHubAccess.Of(GitHubSimulation.Simulation.Url(infrastructure), Timeout, GitHubAppKey.FromFile(GitHubSimulation.AppId, GitHubAppKeys.Pkcs1File())).SdkInitialisations!;
}
