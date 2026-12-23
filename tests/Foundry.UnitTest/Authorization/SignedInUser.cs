using Foundry.Application.Shared;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Authorization;

/// <summary>
/// The rights of a signed-in user, as their identity would state them: the team spaces they belong to and whether they
/// administer the instance. Refuses as the Infrastructure adapter does.
/// </summary>
internal sealed class SignedInUser(IReadOnlyList<TeamSpaceId> teamSpaces, bool administrator, TeamSpaceId? consented = null) : IUserAuthorization
{
    /// <summary>Nadia, who administers the instance and belongs to no team space.</summary>
    public static SignedInUser Administrator() => new([], administrator: true);

    /// <summary>A member of the named team spaces, who does not administer the instance.</summary>
    public static SignedInUser MemberOf(params string[] teamSpaces) => new([.. teamSpaces.Select(space => new TeamSpaceId(space))], administrator: false);

    /// <summary>A reader of the named team spaces, who changes nothing there.</summary>
    public static SignedInUser ReaderOf(params string[] teamSpaces) => new([.. teamSpaces.Select(space => new TeamSpaceId(space))], administrator: false) { Reads = true };

    /// <summary>An agent acting for a person of the named team spaces, who consented it for <paramref name="consented"/>.</summary>
    public static SignedInUser AgentOf(TeamSpaceId? consented, IReadOnlyList<TeamSpaceId> teamSpaces) => new(teamSpaces, administrator: false, consented);

    private bool Reads { get; init; }

    public IReadOnlyList<TeamSpaceId> TeamSpaces() => teamSpaces;

    public IReadOnlyList<TeamSpaceId> ChangeableTeamSpaces() => Reads ? [] : teamSpaces;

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

    /// <summary>An internal person is never refused as a partner.</summary>
    public void RequireInternalUser()
    {
    }
}
