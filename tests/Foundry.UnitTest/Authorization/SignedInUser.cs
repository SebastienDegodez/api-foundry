using Foundry.Application.Shared;
using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Authorization;

/// <summary>
/// The rights of a signed-in user, as their identity would state them: the team spaces they belong to and whether they
/// administer the instance. Refuses as the Infrastructure adapter does.
/// </summary>
internal sealed class SignedInUser(IReadOnlyList<TeamSpaceId> teamSpaces, bool administrator, TeamSpaceId? consented = null) : IUserAuthorization
{
    private const string Reader = "Lecteur de ";
    private const string Manager = "Administratrice d'espace de ";

    /// <summary>Nadia, who administers the instance and belongs to no team space.</summary>
    public static SignedInUser Administrator() => new([], administrator: true);

    /// <summary>An administrator of the instance who also belongs to these team spaces.</summary>
    public static SignedInUser AdministratorAndMemberOf(params string[] teamSpaces) => new([.. teamSpaces.Select(space => new TeamSpaceId(space))], administrator: true);

    /// <summary>A member of the named team spaces, who does not administer the instance.</summary>
    public static SignedInUser MemberOf(params string[] teamSpaces) => new([.. teamSpaces.Select(space => new TeamSpaceId(space))], administrator: false);

    /// <summary>A reader of the named team spaces, who changes nothing there.</summary>
    public static SignedInUser ReaderOf(params string[] teamSpaces) => new([.. teamSpaces.Select(space => new TeamSpaceId(space))], administrator: false) { Reads = true };

    /// <summary>A reader of the team space who was given « API: Modify » on this one API.</summary>
    public static SignedInUser ReaderGiven(ApiName api, string teamSpace) => new([new TeamSpaceId(teamSpace)], administrator: false) { Reads = true, Given = api };

    /// <summary>An administrator of the named team spaces, who manages their APIs and does not administer the instance.</summary>
    public static SignedInUser ManagerOf(params string[] teamSpaces) => new([.. teamSpaces.Select(space => new TeamSpaceId(space))], administrator: false) { Manages = true };

    /// <summary>
    /// The person a scenario describes: « payments-team » for a contributor of it, « Lecteur de payments-team » for a reader,
    /// « Administratrice d'espace de payments-team » for its administrator.
    /// </summary>
    public static SignedInUser Described(string person) =>
        person.StartsWith(Reader, StringComparison.Ordinal) ? ReaderOf(person[Reader.Length..])
        : person.StartsWith(Manager, StringComparison.Ordinal) ? ManagerOf(person[Manager.Length..])
        : MemberOf(person);

    /// <summary>An agent acting for a person of the named team spaces, who consented it for <paramref name="consented"/>.</summary>
    public static SignedInUser AgentOf(TeamSpaceId? consented, IReadOnlyList<TeamSpaceId> teamSpaces) => new(teamSpaces, administrator: false, consented);

    /// <summary>Whether they administer their team spaces, and so manage their APIs.</summary>
    public bool Manages { get; init; }

    /// <summary>The one team space they administer among those they belong to; none when <see cref="Manages"/> says it for all.</summary>
    public TeamSpaceId? ManagedOnly { get; init; }

    /// <summary>The one API they were given « API: Modify » on, whatever their role.</summary>
    private ApiName? Given { get; init; }

    private bool Reads { get; init; }

    public IReadOnlyList<TeamSpaceId> TeamSpaces() => teamSpaces;

    public IReadOnlyList<TeamSpaceId> ChangeableTeamSpaces() => Reads ? [] : teamSpaces;

    public IReadOnlyList<TeamSpaceId> ChangeableTeamSpaces(ApiName api) => api == Given ? teamSpaces : ChangeableTeamSpaces();

    public IReadOnlyList<ApiName> ApisGivenToChange(TeamSpaceId teamSpaceId) => Given is { } api && teamSpaces.Contains(teamSpaceId) ? [api] : [];

    public IReadOnlyList<TeamSpaceId> ManageableTeamSpaces(ApiName api) => Manages ? teamSpaces : ManagedOnly is { } space ? [space] : [];

    public IReadOnlyList<TeamSpaceId> AdministeredTeamSpaces() => Manages ? teamSpaces : ManagedOnly is { } space ? [space] : [];

    public bool AdministersTheInstance() => administrator;

    public TeamSpaceId? ConsentedTeamSpace() => consented;

    public void RequireTeamMember(TeamSpaceId teamSpaceId)
    {
        if (!teamSpaces.Contains(teamSpaceId))
        {
            throw new NotATeamSpaceMemberException(teamSpaceId.Value);
        }
    }

    public void RequireChange(TeamSpaceId teamSpaceId)
    {
        RequireTeamMember(teamSpaceId);
        if (Reads)
        {
            throw new ReaderMayNotChangeException(teamSpaceId.Value);
        }
    }

    public void RequireChange(TeamSpaceId teamSpaceId, ApiName api)
    {
        RequireTeamMember(teamSpaceId);
        if (!ChangeableTeamSpaces(api).Contains(teamSpaceId))
        {
            throw new ReaderMayNotChangeException(teamSpaceId.Value);
        }
    }

    public void RequireAdministrator()
    {
        if (!administrator)
        {
            throw new NotAnAdministratorException();
        }
    }

    /// <summary>An internal person belongs to no partner company.</summary>
    public PartnerCompanyId? PartnerCompany() => null;

    /// <summary>An internal person administers no partner company.</summary>
    public bool AdministersPartnerCompany() => false;

    /// <summary>No agent of a person: nothing was given to it.</summary>
    public void RequireGivenToAdminister(ApiName? api)
    {
    }

    /// <summary>No personal token limits this person.</summary>
    public void RequireTokenPermission(TokenAbility? needed)
    {
    }

    /// <summary>The agent of a person reviews nothing.</summary>
    public void RequireReviewer()
    {
        if (consented is not null)
        {
            throw new ReviewNeedsAPersonException();
        }
    }

    /// <summary>An internal person is never refused as a partner.</summary>
    public void RequireInternalUser()
    {
    }
}
