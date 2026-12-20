using System.Security.Claims;
using Foundry.Application.Shared;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Security;

/// <summary>
/// The rights of the user, read from the <c>groups</c> claim of their identity (PRD H12, §11 Isolation): every group that
/// names a team space is one of theirs, except the instance's administrators' group, which is never a team space. The one
/// place that reads the claims, whatever brought the identity (a bearer token of the CLI, of Microcks or of an agent, the
/// session of the web page). An identity whose issuer (<c>iss</c>) is the federated issuer of a partner company
/// (<paramref name="partnerIssuers"/>, FR-603) is a partner's: none of its groups is ever read as a team space nor as the
/// administrators' group, whatever its name (« payments-team »); it belongs to that company when its groups name it
/// (<c>partner:&lt;company&gt;</c>), to none otherwise.
/// </summary>
internal sealed class ClaimsUserAuthorization(
    Func<ClaimsPrincipal> currentUser, string administratorsGroup, IReadOnlyDictionary<string, PartnerCompanyId> partnerIssuers) : IUserAuthorization
{
    /// <summary>The claim of the user's groups: their team spaces, and the administrators' group.</summary>
    public const string GroupsClaim = "groups";

    /// <summary>The claim of an agent's token naming the team space the person consented the agent for.</summary>
    public const string ConsentClaim = "foundry_space";

    /// <summary>The claim of the issuer of the identity's token.</summary>
    public const string IssuerClaim = "iss";

    public IReadOnlyList<TeamSpaceId> TeamSpaces() =>
        IssuingPartner() is not null ? [] :
        [.. Groups().Where(TeamSpaceId.IsTeamSpace).Where(group => group != administratorsGroup).Distinct(StringComparer.Ordinal)
            .Select(group => new TeamSpaceId(group))];

    public TeamSpaceId? ConsentedTeamSpace() =>
        IssuingPartner() is null && currentUser().FindFirst(ConsentClaim)?.Value is { } space && TeamSpaceId.IsTeamSpace(space) ? new TeamSpaceId(space) : null;

    public void RequireTeamMember(TeamSpaceId teamSpaceId)
    {
        if (!TeamSpaces().Contains(teamSpaceId))
        {
            throw new NotATeamSpaceMemberException(teamSpaceId.Value);
        }
    }

    public void RequireAdministrator()
    {
        if (IssuingPartner() is not null || !Groups().Contains(administratorsGroup, StringComparer.Ordinal))
        {
            throw new NotAnAdministratorException();
        }
    }

    public PartnerCompanyId? PartnerCompany() =>
        IssuingPartner() is { } company && Groups().Contains(company.Group, StringComparer.Ordinal) ? company : null;

    public void RequireInternalUser()
    {
        if (IssuingPartner() is not null)
        {
            throw new NotAnInternalUserException();
        }
    }

    /// <summary>The company whose federated issuer issued the identity; none for an internal identity.</summary>
    private PartnerCompanyId? IssuingPartner() =>
        currentUser().FindFirst(IssuerClaim)?.Value is { Length: > 0 } issuer && partnerIssuers.TryGetValue(issuer.TrimEnd('/'), out var company) ? company : null;

    private IEnumerable<string> Groups() => currentUser().FindAll(GroupsClaim).Select(claim => claim.Value);
}
