using Foundry.UnitTest.Authorization;
using Foundry.Application.TeamSpace;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.SpaceSettings;

/// <summary>
/// The Settings screen of a team space with no <c>config.yaml</c> shows the defaults, valid; a language Foundry does not
/// speak is shown as written, marked not valid (PRD §19, §11 Languages).
/// </summary>
public sealed class RetrieveSpaceSettingsTests
{
    private static readonly TeamSpaceId Team = new("payments-team");

    private readonly InMemorySpaceFolder folder = new();

    [Fact]
    public async Task ATeamSpaceWithoutConfigurationShowsTheDefaults()
    {
        Assert.Equal(new SpaceSettingsViewModel("en", true, "7", true, 1, 30, Manageable: false), await Retrieve());
    }

    [Fact]
    public async Task ALanguageFoundryDoesNotSpeakIsShownAsWrittenMarkedNotValid()
    {
        folder.Configure(Team, "prLanguage: de\n");

        var settings = await Retrieve();
        Assert.Equal(("de", false), (settings.Language, settings.LanguageValid));
    }

    private Task<SpaceSettingsViewModel> Retrieve() =>
        new RetrieveSpaceSettingsUseCase(folder, SignedInUser.MemberOf(Team.Value)).HandleAsync(new RetrieveSpaceSettingsQuery(Team), TestContext.Current.CancellationToken);
}
