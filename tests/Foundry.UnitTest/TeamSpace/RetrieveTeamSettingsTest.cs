using Foundry.Application.TeamSpace;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.UnitTest.Authorization;

namespace Foundry.UnitTest.TeamSpace;

/// <summary>The settings of a team space read from its own folder: its seed when it has one, its pull request language and examples mode.</summary>
public sealed class RetrieveTeamSettingsTest
{
    private static readonly TeamSpaceId Payments = new("payments-team");
    private static readonly TeamSpaceId Claims = new("claims-team");

    [Fact]
    public async Task Reads_the_seed_language_and_examples_mode_of_the_team_space_only()
    {
        var folder = new InMemoryTeamFolder();
        folder.Configure(Payments, "4211", ExamplesMode.RequiredOnly);
        folder.ConfigureWithoutSeed(Claims);
        var settings = new RetrieveTeamSettingsUseCase(folder, Contributor.OfTheTeam);

        Assert.Equal(new TeamSettingsViewModel("payments-team", "4211", "fr", "required-only"), await settings.RetrieveAsync(Payments, TestContext.Current.CancellationToken));
        Assert.Equal(new TeamSettingsViewModel("claims-team", null, "fr", "complete"), await settings.RetrieveAsync(Claims, TestContext.Current.CancellationToken));
    }
}
