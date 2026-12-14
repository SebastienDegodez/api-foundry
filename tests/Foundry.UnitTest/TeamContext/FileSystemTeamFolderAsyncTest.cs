using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.TeamContext;

namespace Foundry.UnitTest.TeamContext;

/// <summary>
/// The asynchronous members of the team folder read <c>config.yaml</c> as the synchronous ones do (E1.1, E2.4, E4.5, §11
/// Isolation): the same primary source, repositories and AI choice, the same refusals, one file read without blocking.
/// Real temporary directories, no double.
/// </summary>
public sealed class FileSystemTeamFolderAsyncTest : IDisposable
{
    private static readonly TeamSpaceId Payments = new("payments-team");

    private readonly string directory = Directory.CreateTempSubdirectory("team-spaces").FullName;

    public void Dispose() => Directory.Delete(directory, recursive: true);

    [Fact]
    public async Task The_configuration_read_asynchronously_gives_the_primary_source_repositories_and_AI_choice_of_the_file()
    {
        Write("sources:\n  primary: microcks\nrepositories:\n  github: [payments/order-api]\nai: openai\n");
        var folder = new FileSystemTeamFolder(directory);

        Assert.Equal(PrimarySource.Microcks.Identifier, (await folder.PrimarySourceAsync(Payments, TestContext.Current.CancellationToken)).Identifier);
        var repositories = await folder.RepositoriesAsync(Payments, TestContext.Current.CancellationToken);
        Assert.True(repositories.Allows(new RepositoryName(Forge.GitHub, "payments/order-api")));
        Assert.Equal(AiProvider.Named("openai"), await folder.AiProviderOfAsync(Payments, TestContext.Current.CancellationToken));
    }

    [Theory]
    [InlineData("")]
    [InlineData("ai: none\n")]
    [InlineData("sources:\n  primary: [not, a, name]\nrepositories: {azure-devops: [contoso/Payments/order-api]}\n")]
    public async Task The_asynchronous_members_answer_as_the_synchronous_ones_for_each_configuration(string configuration)
    {
        Write(configuration);
        var folder = new FileSystemTeamFolder(directory);
        var cancellationToken = TestContext.Current.CancellationToken;

        Assert.Equal(folder.PrimarySource(Payments).Identifier, (await folder.PrimarySourceAsync(Payments, cancellationToken)).Identifier);
        Assert.Equal(folder.Repositories(Payments).Names(), (await folder.RepositoriesAsync(Payments, cancellationToken)).Names());
        Assert.Equal(folder.AiProviderOf(Payments), await folder.AiProviderOfAsync(Payments, cancellationToken));
    }

    [Fact]
    public async Task A_team_space_without_configuration_reads_the_defaults_asynchronously()
    {
        var folder = new FileSystemTeamFolder(directory);
        var cancellationToken = TestContext.Current.CancellationToken;

        Assert.Equal(PrimarySource.Git.Identifier, (await folder.PrimarySourceAsync(Payments, cancellationToken)).Identifier);
        Assert.Empty((await folder.RepositoriesAsync(Payments, cancellationToken)).Names());
        Assert.Null(await folder.AiProviderOfAsync(Payments, cancellationToken));
    }

    [Fact]
    public async Task A_configuration_that_is_not_yaml_is_refused_asynchronously_as_the_synchronous_one_is()
    {
        Write("sources: [\n");
        var folder = new FileSystemTeamFolder(directory);

        Assert.Throws<IOException>(() => folder.PrimarySource(Payments));
        await Assert.ThrowsAsync<IOException>(() => folder.PrimarySourceAsync(Payments, TestContext.Current.CancellationToken).AsTask());
    }

    [Fact]
    public async Task A_null_team_space_is_refused_by_the_asynchronous_members()
    {
        var folder = new FileSystemTeamFolder(directory);

        var primary = await Assert.ThrowsAsync<ArgumentNullException>(() => folder.PrimarySourceAsync(null!, TestContext.Current.CancellationToken).AsTask());
        var repositories = await Assert.ThrowsAsync<ArgumentNullException>(() => folder.RepositoriesAsync(null!, TestContext.Current.CancellationToken).AsTask());
        var ai = await Assert.ThrowsAsync<ArgumentNullException>(() => folder.AiProviderOfAsync(null!, TestContext.Current.CancellationToken).AsTask());

        Assert.Equal(["teamSpaceId", "teamSpaceId", "teamSpaceId"], new[] { primary.ParamName, repositories.ParamName, ai.ParamName });
    }

    private void Write(string configuration)
    {
        var foundry = Directory.CreateDirectory(Path.Combine(directory, Payments.Value, ".foundry")).FullName;
        File.WriteAllText(Path.Combine(foundry, "config.yaml"), configuration);
    }
}
