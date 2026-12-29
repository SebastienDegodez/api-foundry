using Foundry.Application.Shared;
using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Authorization;

/// <summary>
/// A contributor of whatever team space a scenario works in, for the scenarios whose subject is not the rights: those are
/// told by <see cref="SignedInUser"/>.
/// </summary>
internal sealed class Contributor : IUserAuthorization
{
    public static readonly Contributor OfTheTeam = new();

    public IReadOnlyList<TeamSpaceId> TeamSpaces() => [];

    public IReadOnlyList<TeamSpaceId> ChangeableTeamSpaces() => [];

    public IReadOnlyList<TeamSpaceId> ChangeableTeamSpaces(ApiName api) => [];

    public IReadOnlyList<ApiName> ApisGivenToChange(TeamSpaceId teamSpaceId) => [];

    public IReadOnlyList<TeamSpaceId> ManageableTeamSpaces(ApiName api) => [];

    public IReadOnlyList<TeamSpaceId> AdministeredTeamSpaces() => [];

    public bool AdministersTheInstance() => false;

    public TeamSpaceId? ConsentedTeamSpace() => null;

    public void RequireTeamMember(TeamSpaceId teamSpaceId)
    {
    }

    public void RequireChange(TeamSpaceId teamSpaceId)
    {
    }

    public void RequireChange(TeamSpaceId teamSpaceId, ApiName api)
    {
    }

    public void RequireAdministrator() => throw new NotAnAdministratorException();

    public PartnerCompanyId? PartnerCompany() => null;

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

    public void RequireInternalUser()
    {
    }
}
