using Foundry.Application.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Languages;

/// <summary>Double of the team spaces' pull request languages: what each team space was set to by the scenario.</summary>
internal sealed class InMemoryPullRequestLanguages : IPullRequestLanguagesGateway
{
    private readonly Dictionary<TeamSpaceId, Language> languages = [];

    public void Set(TeamSpaceId teamSpaceId, Language language) => languages[teamSpaceId] = language;

    public ValueTask<Language> OfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        ValueTask.FromResult(Of(teamSpaceId));

    public Language Of(TeamSpaceId teamSpaceId) =>
        languages.TryGetValue(teamSpaceId, out var language)
            ? language
            : throw new InvalidOperationException("Langue des PR non réglée pour l'espace " + teamSpaceId.Value);
}
