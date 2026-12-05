using Foundry.Application.Languages;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Languages;

/// <summary>Double of the team spaces' pull request languages: what each team space was set to by the scenario.</summary>
internal sealed class InMemoryPullRequestLanguages : IPullRequestLanguages
{
    private readonly Dictionary<TeamSpaceId, Language> languages = [];

    public void Set(TeamSpaceId teamSpaceId, Language language) => languages[teamSpaceId] = language;

    public Language PullRequestLanguage(TeamSpaceId teamSpaceId) =>
        languages.TryGetValue(teamSpaceId, out var language)
            ? language
            : throw new InvalidOperationException("Langue des PR non réglée pour l'espace " + teamSpaceId.Value);
}
