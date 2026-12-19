using System.Security.Claims;
using Foundry.Application.Shared;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Security;

/// <summary>
/// The rights of the user, read from the <c>groups</c> claim of their identity (PRD H12, §11 Isolation): every group that
/// names a team space is one of theirs, except the instance's administrators' group, which is never a team space. The one
/// place that reads the claims, whatever brought the identity (a bearer token of the CLI, of Microcks or of an agent, the
/// session of the web page).
/// </summary>
internal sealed class ClaimsUserAuthorization(Func<ClaimsPrincipal> currentUser, string administratorsGroup) : IUserAuthorization
{
    /// <summary>The claim of the user's groups: their team spaces, and the administrators' group.</summary>
    public const string GroupsClaim = "groups";

    /// <summary>The claim of an agent's token naming the team space the person consented the agent for.</summary>
    public const string ConsentClaim = "foundry_space";

    public IReadOnlyList<TeamSpaceId> TeamSpaces() =>
        [.. Groups().Where(TeamSpaceId.IsTeamSpace).Where(group => group != administratorsGroup).Distinct(StringComparer.Ordinal)
            .Select(group => new TeamSpaceId(group))];

    public TeamSpaceId? ConsentedTeamSpace() =>
        currentUser().FindFirst(ConsentClaim)?.Value is { } space && TeamSpaceId.IsTeamSpace(space) ? new TeamSpaceId(space) : null;

    public void RequireTeamMember(TeamSpaceId teamSpaceId)
    {
        if (!TeamSpaces().Contains(teamSpaceId))
        {
            throw new NotATeamSpaceMemberException(teamSpaceId.Value);
        }
    }

    public void RequireAdministrator()
    {
        if (!Groups().Contains(administratorsGroup, StringComparer.Ordinal))
        {
            throw new NotAnAdministratorException();
        }
    }

    private IEnumerable<string> Groups() => currentUser().FindAll(GroupsClaim).Select(claim => claim.Value);
}
