using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Whether the caller manages an API (the right « API: Manage », A2.2), which adds to the ownership of the API and never
/// replaces it: <paramref name="Team"/>, the first owner team whose space they administer or gave them the right on this API; else <paramref name="MissingIn"/>,
/// the first owner team they belong to without that right; neither for anyone outside the owner teams.
/// </summary>
internal sealed record ApiManagement(TeamSpaceId? Team, TeamSpaceId? MissingIn)
{
    internal static ApiManagement Of(ApiName api, InternalCatalogue? kept, IUserAuthorization authorization) =>
        kept?.OwnerTeamOf(api, authorization.ManageableTeamSpaces(api)) is { } team
            ? new ApiManagement(team, null)
            : new ApiManagement(null, kept?.OwnerTeamOf(api, authorization.TeamSpaces()));

    /// <summary>
    /// The team the caller decides for; none for anyone outside the owner teams, whom each decision refuses in its own words.
    /// A member of the owner team without the right is refused with <see cref="ApiManagementMissingException"/>.
    /// </summary>
    internal TeamSpaceId? DecidingTeam() => MissingIn is { } team ? throw new ApiManagementMissingException(team.Value) : Team;
}
