using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Domain.TeamSpace;

namespace Foundry.Infrastructure.Pending;

/// <summary>
/// Stands for each team's <c>.foundry</c> folder until it is read from disk (EP-015, PR #402) and for the team files of
/// the Gherkin mappings, the declared links and transitions and the allowed repositories (Java's <c>FileSystemTeam…</c>
/// adapters, not ported yet): every team space reads as one without folder, its defaults (English pull requests, no seed,
/// no dictionary, no mapping, no link, no transition) and no repository it may reach.
/// </summary>
public sealed class EmptyTeamFolder : ITeamFolderGateway, ITeamMappingsGateway, ITeamRepositoriesGateway, ITeamLinkFilesGateway, ITeamTransitionFilesGateway
{
    public TeamConfiguration Configuration(TeamSpaceId teamSpaceId) => new((Seed?)null, PullRequestLanguage.Configured(null));

    public DictionaryNames Dictionaries(TeamSpaceId teamSpaceId) => DictionaryNames.None;

    public IReadOnlyList<TeamDictionary> ReadDictionaries(TeamSpaceId teamSpaceId) => [];

    public GherkinMappings Gherkin(TeamSpaceId teamSpaceId) => GherkinMappings.None();

    public AllowedRepositories Repositories(TeamSpaceId teamSpaceId) => AllowedRepositories.None();

    public IReadOnlyList<ITeamLinkFilesGateway.DeclaredLink> Links(TeamSpaceId teamSpaceId) => [];

    public IReadOnlyList<ITeamTransitionFilesGateway.DeclaredTransition> Transitions(TeamSpaceId teamSpaceId) => [];
}
