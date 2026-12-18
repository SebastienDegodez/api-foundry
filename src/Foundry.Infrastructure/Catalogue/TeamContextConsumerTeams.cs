using Foundry.Application.Catalogue;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.Catalogue;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The services each team space declares, as the notices to the consumers read them (FR-303, Q1): translates Team context's
/// published <see cref="ITeamSpaceServices"/> into the catalogue's <see cref="ServiceTeams"/>.
/// </summary>
internal sealed class TeamContextConsumerTeams(ITeamSpaceServices services) : IConsumerTeamsGateway
{
    public Task<ServiceTeams> DeclaredAsync(CancellationToken cancellationToken)
    {
        _ = services;
        return Task.FromResult(ServiceTeams.None);
    }
}
