using Foundry.Api.Shared;
using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;

namespace Foundry.Api.Access;

/// <summary>How the routes of the Administration read the team space and whom a decision is about; what cannot be read is refused with <c>MalformedRequest</c> (400).</summary>
internal static class AccessRequests
{
    internal static TeamSpaceId SpaceOf(string space) =>
        TeamSpaceId.IsTeamSpace(space) ? new TeamSpaceId(space) : throw new MalformedRequestException("space");

    internal static RoleHolder HolderOf(string? kind, string? name) => kind switch
    {
        "group" => GroupName.Named(name) ?? throw new MalformedRequestException("name"),
        "person" => PersonEmail.Named(name) ?? throw new MalformedRequestException("name"),
        _ => throw new MalformedRequestException("kind"),
    };

    internal static SpaceRole RoleOf(string? role) => role switch
    {
        "reader" => SpaceRole.Reader,
        "contributor" => SpaceRole.Contributor,
        "administrator" => SpaceRole.Administrator,
        _ => throw new MalformedRequestException("role"),
    };
}
