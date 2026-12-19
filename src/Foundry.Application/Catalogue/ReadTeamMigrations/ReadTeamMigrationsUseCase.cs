using Foundry.Application.Shared;

namespace Foundry.Application.Catalogue;

/// <summary>Handles <see cref="ReadTeamMigrationsQuery"/> (FR-305, FR-303, NFR-02, NFR-03).</summary>
public sealed class ReadTeamMigrationsUseCase(IKeptCatalogueGateway catalogue, IConsumerTeamsGateway teams, IUserAuthorization authorization)
{
    public Task<TeamMigrationsViewModel> HandleAsync(ReadTeamMigrationsQuery query, CancellationToken cancellationToken)
    {
        _ = (catalogue, teams, authorization);
        return Task.FromResult(TeamMigrationsViewModel.None);
    }
}
