using Foundry.Application.ClientGeneration;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.AzureDevOps;
using Foundry.IntegrationTest.Containers;

namespace Foundry.IntegrationTest.Forges;

/// <summary>
/// An SDK repository read on Azure DevOps with Foundry's PAT or Entra token (EP-007), against Azure DevOps simulated by a real
/// Microcks in a container (<see cref="AzureDevOpsSimulation"/>, PRD §11 Tests), whose dispatchers take only the six rights
/// evaluated on the repository and on its project; the root of its default branch, nothing in a repository without a commit.
/// Every call reads: none creates a repository.
/// </summary>
[Collection(SharedInfrastructure.MicrocksCollection)]
public sealed class AzureDevOpsSdkRepositoriesTests(SharedInfrastructure infrastructure) : IClassFixture<StartedContainers>
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);

    [Theory]
    [InlineData(AzureDevOpsSimulation.WriteToken, "pat")]
    [InlineData(AzureDevOpsSimulation.BearerToken, "bearer")]
    public async Task An_identity_that_holds_the_five_rights_holds_every_right_an_SDK_needs(string token, string kind) =>
        (await Reader(token, kind).RightsOnAsync(Named("acme-payments-sdk-dotnet"), TestContext.Current.CancellationToken))!.RequireSdkRights();

    [Fact]
    public async Task An_identity_that_may_not_create_a_branch_misses_the_right_to_write_the_code() =>
        Assert.Equal([AzureDevOpsRight.WriteCode], await MissingOnAsync("acme-payments-sdk-read-only"));

    [Fact]
    public async Task An_identity_without_a_right_on_the_pipelines_of_the_project_misses_both() =>
        Assert.Equal([AzureDevOpsRight.CreatePipeline, AzureDevOpsRight.RunBuild], await MissingOnAsync("acme-payments-sdk-unrun"));

    [Theory]
    [InlineData(AzureDevOpsSimulation.CodeToken, AzureDevOpsRight.ReadRights)]
    [InlineData(AzureDevOpsSimulation.ReadToken, AzureDevOpsRight.ReadRights)]
    public async Task A_token_without_the_scope_of_the_rights_names_the_right_it_lacks(string token, string right) =>
        Assert.Equal([right], (await Assert.ThrowsAsync<SdkRepositoryRightMissingException>(
            () => Reader(token).RightsOnAsync(Named("acme-payments-sdk-dotnet"), TestContext.Current.CancellationToken))).Missing);

    // The sign-in page (203) of a token expired, and the 401 of one Azure DevOps does not know: no right would mend it.
    [Theory]
    [InlineData(AzureDevOpsSimulation.ExpiredToken)]
    [InlineData("foundry-azure-devops-unknown-pat")]
    public async Task A_token_Azure_DevOps_no_longer_takes_is_told_as_such_and_not_as_a_missing_right(string token) =>
        Assert.Equal(Forge.AzureDevOps, (await Assert.ThrowsAsync<SdkForgeTokenRefusedException>(
            () => Reader(token).NameOfAsync(Named("acme-payments-sdk-dotnet"), TestContext.Current.CancellationToken))).Forge);

    [Theory]
    [InlineData("contoso/Payments/acme-payments-sdk-dotnet")]
    [InlineData("contoso/payments/ACME-payments-sdk-dotnet")]
    [InlineData("contoso/9e8d7c6b-5a4f-4e3d-8c2b-1a0f9e8d7c6b/79500000-0000-4000-8000-000000000001")]
    public async Task A_repository_written_in_another_case_or_by_an_id_is_named_as_Azure_DevOps_names_it(string written) =>
        Assert.Equal(Named("acme-payments-sdk-dotnet"), await Reader().NameOfAsync(new RepositoryName(Forge.AzureDevOps, written), TestContext.Current.CancellationToken));

    [Fact]
    public async Task A_repository_the_identity_does_not_see_has_no_name() =>
        Assert.Null(await Reader().NameOfAsync(Named("unknown-api"), TestContext.Current.CancellationToken));

    // Its pipelines have no agent hosted by Microsoft: no exchange is tried.
    [Fact]
    public async Task On_an_Azure_DevOps_Server_no_SDK_repository_is_read_nor_initialised()
    {
        var server = AzureDevOpsAccess.Of(new Uri("https://tfs.acme.example/tfs"), Timeout, AzureDevOpsToken.FromFile(AzureDevOpsSimulation.TokenFile(AzureDevOpsSimulation.WriteToken), "pat"));

        var refused = await Assert.ThrowsAsync<SdkRepositoryForgeNotServedException>(() => server.SdkRepositories!.NameOfAsync(Named("acme-payments-sdk-dotnet"), TestContext.Current.CancellationToken));

        Assert.Equal((Forge.AzureDevOps, "Azure DevOps Server"), (refused.Forge, refused.Named));
        Assert.Null(server.SdkInitialisations);
    }

    [Fact]
    public void Azure_DevOps_Services_serves_SDK_repositories() =>
        Assert.NotNull(AzureDevOpsAccess.Of(new Uri("https://dev.azure.com"), Timeout, AzureDevOpsToken.FromFile(AzureDevOpsSimulation.TokenFile(AzureDevOpsSimulation.WriteToken), "pat")).SdkInitialisations);

    [Fact]
    public async Task A_repository_the_identity_does_not_see_has_no_rights() =>
        Assert.Null(await Reader().RightsOnAsync(Named("unknown-api"), TestContext.Current.CancellationToken));

    [Fact]
    public async Task An_organization_whose_builds_name_no_right_to_create_a_pipeline_leaves_the_repository_unchecked() =>
        Assert.Equal(Forge.AzureDevOps, (await Assert.ThrowsAsync<SdkRepositoryForgeUnavailableException>(
            () => Reader().RightsOnAsync(new RepositoryName(Forge.AzureDevOps, "northwind/Payments/acme-payments-sdk-dotnet"), TestContext.Current.CancellationToken))).Forge);

    [Theory]
    [InlineData("acme-payments-sdk-dotnet")]
    [InlineData("acme-payments-sdk-empty")]
    public async Task A_repository_with_its_starter_files_or_without_a_commit_is_ready_for_an_SDK(string repository) =>
        (await Reader().RootOfAsync(Named(repository), TestContext.Current.CancellationToken)).RequireOnlyStarterFiles();

    [Fact]
    public async Task The_root_of_a_filled_repository_names_its_files_and_folders_in_excess() =>
        Assert.Equal(["docs"], Assert.Throws<SdkRepositoryNotEmptyException>(
            (await Reader().RootOfAsync(Named("acme-payments-sdk-filled"), TestContext.Current.CancellationToken)).RequireOnlyStarterFiles).Extra);

    [Fact]
    public async Task The_root_of_a_repository_the_identity_does_not_see_is_refused() =>
        Assert.Equal(Named("unknown-api"), (await Assert.ThrowsAsync<SdkRepositoryNotReachableException>(
            () => Reader().RootOfAsync(Named("unknown-api"), TestContext.Current.CancellationToken))).Repository);

    [Fact]
    public async Task An_Azure_DevOps_that_does_not_answer_leaves_the_repository_unchecked()
    {
        var unreachable = Access(new Uri("http://127.0.0.1:9"), AzureDevOpsSimulation.WriteToken, "pat");

        var refused = await Assert.ThrowsAsync<SdkRepositoryForgeUnavailableException>(() => unreachable.RightsOnAsync(Named("acme-payments-sdk-dotnet"), TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<SdkRepositoryForgeUnavailableException>(() => unreachable.RootOfAsync(Named("acme-payments-sdk-dotnet"), TestContext.Current.CancellationToken));

        Assert.Equal(Forge.AzureDevOps, refused.Forge);
    }

    [Fact]
    public void Without_a_token_no_SDK_repository_is_read_nor_initialised()
    {
        var none = AzureDevOpsAccess.None();

        Assert.Equal((null, null), (none.SdkRepositories, none.SdkInitialisations));
    }

    private async Task<IReadOnlyList<string>> MissingOnAsync(string repository)
    {
        var rights = await Reader().RightsOnAsync(Named(repository), TestContext.Current.CancellationToken);
        return Assert.Throws<SdkRepositoryRightMissingException>(() => rights!.RequireSdkRights()).Missing;
    }

    private static RepositoryName Named(string repository) => new(Forge.AzureDevOps, "contoso/Payments/" + repository);

    private ISdkRepositoryForgesGateway Reader(string token = AzureDevOpsSimulation.WriteToken, string kind = "pat") =>
        Access(AzureDevOpsSimulation.Simulation.Url(infrastructure), token, kind);

    private static ISdkRepositoryForgesGateway Access(Uri url, string token, string kind) =>
        AzureDevOpsAccess.Of(url, Timeout, AzureDevOpsToken.FromFile(AzureDevOpsSimulation.TokenFile(token), kind)).SdkRepositories!;
}
