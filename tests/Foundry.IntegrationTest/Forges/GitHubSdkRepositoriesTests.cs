using Foundry.Application.ClientGeneration;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.GitHub;
using Foundry.IntegrationTest.Containers;

namespace Foundry.IntegrationTest.Forges;

/// <summary>
/// An SDK repository read on GitHub as the GitHub App (EP-007), against GitHub simulated by a real Microcks in a container
/// (<see cref="GitHubSimulation"/>, PRD §11 Tests): the rights in writing of the App's installation, without any token of a
/// person, none where the App is not installed; the root of its default branch with a token limited to the repository and to
/// <c>contents: read</c>, nothing in an empty repository. Every call reads: none creates a repository.
/// </summary>
[Collection(SharedInfrastructure.MicrocksCollection)]
public sealed class GitHubSdkRepositoriesTests(SharedInfrastructure infrastructure) : IClassFixture<StartedContainers>
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);

    [Fact]
    public async Task The_installation_with_contents_pull_requests_and_workflows_in_writing_holds_every_right_an_SDK_needs()
    {
        var rights = await Reader().RightsOnAsync(Named("acme-payments-sdk-dotnet"), TestContext.Current.CancellationToken);

        Assert.NotNull(rights);
        rights.RequireSdkRights();
    }

    [Fact]
    public async Task The_installation_without_workflows_names_the_right_missing()
    {
        var rights = await Reader().RightsOnAsync(Named("acme-payments-sdk-java"), TestContext.Current.CancellationToken);

        Assert.Equal(["workflows: write"], Assert.Throws<SdkRepositoryRightMissingException>(() => rights!.RequireSdkRights()).Missing);
    }

    [Fact]
    public async Task A_repository_the_App_is_not_installed_on_has_no_rights() =>
        Assert.Null(await Reader().RightsOnAsync(new RepositoryName(Forge.GitHub, "payments/unknown-api"), TestContext.Current.CancellationToken));

    [Fact]
    public async Task The_root_of_a_repository_GitHub_created_holds_only_its_starter_files() =>
        (await Reader().RootOfAsync(Named("acme-payments-sdk-dotnet"), TestContext.Current.CancellationToken)).RequireOnlyStarterFiles();

    [Fact]
    public async Task The_root_of_a_filled_repository_names_its_files_and_folders_in_excess() =>
        Assert.Equal(["Program.cs", "src"], Assert.Throws<SdkRepositoryNotEmptyException>(
            (await Reader().RootOfAsync(Named("acme-payments-sdk-filled"), TestContext.Current.CancellationToken)).RequireOnlyStarterFiles).Extra);

    [Fact]
    public async Task A_repository_without_a_commit_holds_nothing() =>
        (await Reader().RootOfAsync(Named("acme-payments-sdk-empty"), TestContext.Current.CancellationToken)).RequireOnlyStarterFiles();

    [Fact]
    public async Task The_root_of_a_repository_the_App_is_not_installed_on_is_refused() =>
        Assert.Equal(new RepositoryName(Forge.GitHub, "payments/unknown-api"), (await Assert.ThrowsAsync<SdkRepositoryNotReachableException>(
            () => Reader().RootOfAsync(new RepositoryName(Forge.GitHub, "payments/unknown-api"), TestContext.Current.CancellationToken))).Repository);

    [Fact]
    public async Task A_GitHub_that_does_not_answer_leaves_the_repository_unchecked()
    {
        var unreachable = GitHubAccess.Of(new Uri("http://127.0.0.1:9"), Timeout, GitHubAppKey.FromFile(GitHubSimulation.AppId, GitHubAppKeys.Pkcs1File())).SdkRepositories!;

        var refused = await Assert.ThrowsAsync<SdkRepositoryForgeUnavailableException>(() => unreachable.RightsOnAsync(Named("acme-payments-sdk-dotnet"), TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<SdkRepositoryForgeUnavailableException>(() => unreachable.RootOfAsync(Named("acme-payments-sdk-dotnet"), TestContext.Current.CancellationToken));

        Assert.Equal(Forge.GitHub, refused.Forge);
    }

    private static RepositoryName Named(string repository) => new(Forge.GitHub, "payments-team/" + repository);

    private ISdkRepositoryForgesGateway Reader() =>
        GitHubAccess.Of(GitHubSimulation.Simulation.Url(infrastructure), Timeout, GitHubAppKey.FromFile(GitHubSimulation.AppId, GitHubAppKeys.Pkcs1File())).SdkRepositories!;
}
