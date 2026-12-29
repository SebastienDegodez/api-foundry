using Foundry.Application.Shared;
using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Authorization;

/// <summary>
/// The rights of a person signed in through the federated issuer of a partner company (FR-603), as the Infrastructure
/// adapter reads them: no team space and never an administrator, whatever groups the identity carries; the company their
/// groups name, none when they name none. Refuses as the adapter does.
/// </summary>
internal sealed class PartnerUser(PartnerCompanyId? company) : IUserAuthorization
{
    /// <summary>A person of this company, their identity naming it.</summary>
    public static PartnerUser Of(string company) => new(new PartnerCompanyId(company));

    public IReadOnlyList<TeamSpaceId> TeamSpaces() => [];

    public IReadOnlyList<TeamSpaceId> ChangeableTeamSpaces() => [];

    public IReadOnlyList<TeamSpaceId> ChangeableTeamSpaces(ApiName api) => [];

    public IReadOnlyList<ApiName> ApisGivenToChange(TeamSpaceId teamSpaceId) => [];

    public IReadOnlyList<TeamSpaceId> ManageableTeamSpaces(ApiName api) => [];

    public IReadOnlyList<TeamSpaceId> AdministeredTeamSpaces() => [];

    public bool AdministersTheInstance() => false;

    public TeamSpaceId? ConsentedTeamSpace() => null;

    public void RequireTeamMember(TeamSpaceId teamSpaceId) => throw new NotATeamSpaceMemberException(teamSpaceId.Value);

    public void RequireChange(TeamSpaceId teamSpaceId) => throw new NotATeamSpaceMemberException(teamSpaceId.Value);

    public void RequireChange(TeamSpaceId teamSpaceId, ApiName api) => throw new NotATeamSpaceMemberException(teamSpaceId.Value);

    public void RequireAdministrator() => throw new NotAnAdministratorException();

    public PartnerCompanyId? PartnerCompany() => company;

    public bool AdministersPartnerCompany() => false;

    /// <summary>No agent of a person: nothing was given to it.</summary>
    public void RequireGivenToAdminister(ApiName? api)
    {
    }

    /// <summary>No personal token limits this person.</summary>
    public void RequireTokenPermission(TokenAbility? needed)
    {
    }

    /// <summary>A person, who reviews by themselves.</summary>
    public void RequireReviewer()
    {
    }

    public void RequireInternalUser() => throw new NotAnInternalUserException();
}
