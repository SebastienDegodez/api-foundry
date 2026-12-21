using System.Security.Claims;
using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Security;

/// <summary>
/// The rights of the user, read from the <c>groups</c> claim of their identity (PRD H12, §11 Isolation): every group that
/// names a team space is one of theirs, except the instance's administrators' group, which is never a team space. The one
/// place that reads the claims, whatever brought the identity (a bearer token of the CLI, of Microcks or of an agent, the
/// session of the web page). An identity whose issuer (<c>iss</c>) is the federated issuer of a partner company
/// (<paramref name="partners"/>, FR-603) is a partner's: none of its groups is ever read as a team space nor as the
/// administrators' group, whatever its name (« payments-team »); it belongs to that company when its groups name it
/// (<c>partner:&lt;company&gt;</c>) or when it is that of the administrator declared for it, to none otherwise. The
/// administrator is told by their e-mail address (<c>email</c>, Q3), whatever its case, unless the issuer says that it did
/// not verify it (<c>email_verified</c>).
/// </summary>
internal sealed class ClaimsUserAuthorization(
    Func<ClaimsPrincipal> currentUser, string administratorsGroup, Func<PartnerCompanies> partners) : IUserAuthorization
{
    /// <summary>The claim of the user's groups: their team spaces, and the administrators' group.</summary>
    public const string GroupsClaim = "groups";

    /// <summary>The claim of an agent's token naming the team space the person consented the agent for.</summary>
    public const string ConsentClaim = "foundry_space";

    /// <summary>The claim of the issuer of the identity's token.</summary>
    public const string IssuerClaim = "iss";

    /// <summary>The claim of the e-mail address, which names the administrator of a partner company.</summary>
    public const string EmailClaim = "email";

    /// <summary>The claim by which an issuer says whether it verified the e-mail address.</summary>
    public const string EmailVerifiedClaim = "email_verified";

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
        IssuingPartner() is { } company && (Groups().Contains(company.Id.Group, StringComparer.Ordinal) || IsAdministeredByTheUser(company)) ? company.Id : null;

    public bool AdministersPartnerCompany() => IssuingPartner() is { } company && IsAdministeredByTheUser(company);

    public void RequireInternalUser()
    {
        if (IssuingPartner() is not null)
        {
            throw new NotAnInternalUserException();
        }
    }

    /// <summary>The company whose federated issuer issued the identity; none for an internal identity.</summary>
    private FederatedCompany? IssuingPartner() =>
        PartnerIssuer.Read(currentUser().FindFirst(IssuerClaim)?.Value) is { } issuer ? partners().FederatedBy(issuer)?.Declared : null;

    private bool IsAdministeredByTheUser(FederatedCompany company) =>
        company.IsAdministeredBy(currentUser().FindFirst(EmailClaim)?.Value) && IsVerifiedOrUnsaid(currentUser().FindFirst(EmailVerifiedClaim)?.Value);

    private static bool IsVerifiedOrUnsaid(string? verified) => verified is null || (bool.TryParse(verified, out var yes) && yes);

    private IEnumerable<string> Groups() => currentUser().FindAll(GroupsClaim).Select(claim => claim.Value);
}
