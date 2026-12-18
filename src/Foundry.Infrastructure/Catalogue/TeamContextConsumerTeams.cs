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
    public async Task<ServiceTeams> DeclaredAsync(CancellationToken cancellationToken) =>
        ServiceTeams.Of((await services.DeclaredAsync(cancellationToken)).Select(declared => new ServiceDeclaration(new ServiceName(declared.Service), declared.TeamSpace)));
}
