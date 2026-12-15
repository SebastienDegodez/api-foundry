using Foundry.Application.TeamSpace;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Proposal;
using Foundry.Infrastructure.TeamContext;

namespace Foundry.UnitTest.ProposalAdapters;

/// <summary>The language of a team's pull requests, read from its own <c>.foundry/config.yaml</c> through the team folder (E1.21).</summary>
public sealed class TeamFolderPullRequestLanguagesTests : IDisposable
{
    private static readonly TeamSpaceId Payments = new("payments-team");

    private readonly string directory = Directory.CreateTempSubdirectory("pr-languages").FullName;

    [Theory]
    [InlineData("prLanguage: fr\n", "fr")]
    [InlineData("prLanguage: en\n", "en")]
    [InlineData("seed: 42\nprLanguage: fr\n", "fr")]
    public async Task TheConfiguredLanguageIsTheTeamsOwn(string configuration, string tag)
    {
        Write(configuration);

        Assert.Equal(tag, (await Languages().OfAsync(Payments, TestContext.Current.CancellationToken)).Tag);
    }

    [Theory]
    [InlineData("seed: 42\n")]
    [InlineData("")]
    public async Task ATeamThatNamesNoLanguageWritesEnglish(string configuration)
    {
        Write(configuration);

        Assert.Same(Language.English, await Languages().OfAsync(Payments, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task ATeamWithoutFolderWritesEnglish() =>
        Assert.Same(Language.English, await Languages().OfAsync(new TeamSpaceId("unknown-team"), TestContext.Current.CancellationToken));

    [Theory]
    [InlineData("prLanguage: fr\n", "fr")]
    [InlineData("seed: 42\n", "en")]
    public async Task The_language_is_read_asynchronously_as_the_synchronous_read_gives_it(string configuration, string tag)
    {
        Write(configuration);

        Assert.Equal(tag, (await Languages().OfAsync(Payments, TestContext.Current.CancellationToken)).Tag);
    }

    [Fact]
    public async Task A_team_without_folder_writes_english_asynchronously() =>
        Assert.Same(Language.English, await Languages().OfAsync(new TeamSpaceId("unknown-team"), TestContext.Current.CancellationToken));

    public void Dispose() => Directory.Delete(directory, recursive: true);

    private TeamFolderPullRequestLanguages Languages() => new(new TeamSpaceSettings(new FileSystemTeamFolder(directory), new FileSystemTeamFolder(directory)));

    private void Write(string configuration)
    {
        var file = Path.Combine(directory, Payments.Value, ".foundry", "config.yaml");
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, configuration);
    }
}
