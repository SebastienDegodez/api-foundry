using Foundry.Application.Shared;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ReadTeamMigrationsQuery"/> (FR-305, FR-303, NFR-02, NFR-03): from the most recent comparison of the
/// API the last pass kept and the calls of its two versions by calling service the last count kept, the teams migrated over
/// the teams seen, each service led to the team space that declares it, else counted as a team of its own (Q5), through
/// <see cref="IConsumerTeamsGateway"/>, and the teams subscribed without traffic apart (Q1). The names of the teams go to the
/// owner team of the API alone, the teams of the caller read through <see cref="IUserAuthorization"/>; any other caller reads
/// the counts only (Q3). Nothing without comparison. Reading never reads Microcks nor the traffic.
/// </summary>
public sealed class ReadTeamMigrationsUseCase(IKeptCatalogueGateway catalogue, IConsumerTeamsGateway teams, IUserAuthorization authorization)
{
    public async Task<TeamMigrationsViewModel> HandleAsync(ReadTeamMigrationsQuery query, CancellationToken cancellationToken)
    {
        var kept = await SeenCatalogue.ReadAsync(catalogue, authorization, cancellationToken);
        kept.RequireOwned(query.Api);
        if (kept?.LatestComparisonOf(query.Api) is not { } comparison)
        {
            return TeamMigrationsViewModel.None;
        }

        var migrations = kept.VersionCalls.MigrationOf(comparison, await teams.DeclaredAsync(cancellationToken), await teams.SubscribedAsync(cancellationToken));
        var owner = kept.OwnerTeamOf(query.Api, authorization.TeamSpaces()) is not null;
        return TeamMigrationsViewModel.Of(comparison.Versions(), migrations, kept.VersionCalls.CountedAt, owner);
    }
}
