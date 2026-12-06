using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Domain.TeamSpace;

namespace Foundry.Infrastructure.Pending;

/// <summary>
/// Stands for the team files of the Gherkin mappings, the declared links and transitions and the allowed repositories
/// (Java's <c>FileSystemTeam…</c> adapters, not ported yet): every team space reads as one without mapping, link or
/// transition, and no repository it may reach.
/// </summary>
public sealed class EmptyTeamFolder : ITeamMappingsGateway, ITeamRepositoriesGateway, ITeamLinkFilesGateway, ITeamTransitionFilesGateway
{
    public GherkinMappings Gherkin(TeamSpaceId teamSpaceId) => GherkinMappings.None();

    public AllowedRepositories Repositories(TeamSpaceId teamSpaceId) => AllowedRepositories.None();

    public IReadOnlyList<ITeamLinkFilesGateway.DeclaredLink> Links(TeamSpaceId teamSpaceId) => [];

    public IReadOnlyList<ITeamTransitionFilesGateway.DeclaredTransition> Transitions(TeamSpaceId teamSpaceId) => [];
}
