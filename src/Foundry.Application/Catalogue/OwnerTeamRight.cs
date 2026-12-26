using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Whether the caller has a right on an API that its owner team keeps to some of its members (A2.2), which adds to the ownership
/// of the API and never replaces it: <paramref name="Team"/>, the first owner team where they have it; else
/// <paramref name="MissingIn"/>, the first owner team they belong to without it; neither for anyone outside the owner teams.
/// Asked of an API no team owns, it is refused with <see cref="ApiWithoutOwnerException"/>: nobody decides of it nor reads its
/// decisions (A4.2). It is asked of the catalogue as the person sees it, so that this refusal never tells of an API hidden from them.
/// </summary>
internal sealed record OwnerTeamRight(TeamSpaceId? Team, TeamSpaceId? MissingIn, Func<string, Exception> Refusal)
{
    /// <summary>« API: Manage », of who administers the space or was given this very API.</summary>
    internal static OwnerTeamRight ToManage(ApiName api, InternalCatalogue? seen, IUserAuthorization caller) =>
        Of(api, seen, caller.ManageableTeamSpaces(api), caller.TeamSpaces(), team => new ApiManagementMissingException(team));

    /// <summary>« Partners: Manage », of who administers the space: what leaves the company is not given with a single API.</summary>
    internal static OwnerTeamRight ToManagePartners(ApiName api, InternalCatalogue? seen, IUserAuthorization caller) =>
        Of(api, seen, caller.AdministeredTeamSpaces(), caller.TeamSpaces(), team => new PartnersManagementMissingException(team));

    /// <summary>
    /// The team the caller decides for; none for anyone outside the owner teams, whom each decision refuses in its own words.
    /// A member of the owner team without the right is refused, naming it.
    /// </summary>
    internal TeamSpaceId? DecidingTeam() => MissingIn is { } team ? throw Refusal(team.Value) : Team;

    private static OwnerTeamRight Of(
        ApiName api, InternalCatalogue? seen, IReadOnlyCollection<TeamSpaceId> having, IReadOnlyCollection<TeamSpaceId> memberOf, Func<string, Exception> refusal)
    {
        seen.RequireOwned(api);
        var team = seen?.OwnerTeamOf(api, having);
        return new(team, team is null ? seen?.OwnerTeamOf(api, memberOf) : null, refusal);
    }
}
