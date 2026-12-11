using System.Security.Claims;
using Foundry.Domain.SharedKernel;

namespace Foundry.Api.Security;

/// <summary>
/// The team space of the current request (§11 Isolation, PRD H12): the caller's OIDC identity lists their team spaces in
/// its <c>groups</c> claim, read as roles. The <c>Foundry-Team-Space</c> header names the one the caller works in; without
/// it, the caller's only team space. The group of the instance's administrators (<c>foundry.admin.group</c>) is never a
/// team space. A translation at the boundary: no use case sees the identity.
/// </summary>
internal sealed class CallerTeamSpace(FoundryAdministrators administrators)
{
    public const string Header = "Foundry-Team-Space";

    /// <summary>
    /// The team space the request works in; refused when the caller does not belong to the one they name, or names none
    /// while belonging to none or several.
    /// </summary>
    public TeamSpaceId Of(HttpContext context)
    {
        var caller = context.User;
        if (context.Request.Headers.TryGetValue(Header, out var named))
        {
            return Member(caller, named.ToString());
        }

        var teamSpaces = TeamsOf(caller);
        return teamSpaces.Count == 1 ? teamSpaces[0] : throw new TeamSpaceNotChosenException();
    }

    /// <summary>
    /// Every team space of the caller (« Mes API » of the catalogue, FR-101): the groups of their identity that are team
    /// spaces, never the administrators' group, each once. The <c>Foundry-Team-Space</c> header plays no part.
    /// </summary>
    public IReadOnlyList<TeamSpaceId> TeamsOf(ClaimsPrincipal caller) =>
        [.. caller.FindAll(FoundrySecurity.RoleClaim).Select(claim => claim.Value)
            .Where(TeamSpaceId.IsTeamSpace).Where(role => role != administrators.Group).Distinct(StringComparer.Ordinal)
            .Select(role => new TeamSpaceId(role))];

    private TeamSpaceId Member(ClaimsPrincipal caller, string named) =>
        TeamSpaceId.IsTeamSpace(named) && named != administrators.Group && caller.IsInRole(named)
            ? new TeamSpaceId(named)
            : throw new NotATeamSpaceMemberException(named);
}

/// <summary>
/// The OIDC group of the instance's administrators (E4.5, <c>foundry.admin.group</c>, <c>FOUNDRY_ADMIN_GROUP</c>, default
/// <c>foundry-admins</c>): only they open the Administration screen; never a team space.
/// </summary>
internal sealed record FoundryAdministrators(string Group)
{
    /// <summary>Refuses a caller who does not administer the instance.</summary>
    public void Check(ClaimsPrincipal caller)
    {
        if (!caller.IsInRole(Group))
        {
            throw new NotAnAdministratorException();
        }
    }
}
