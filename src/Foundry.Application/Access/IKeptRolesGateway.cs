using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Access;

/// <summary>Port: the roles of a team space, as the administrators decided them (A2.2), only read.</summary>
public interface IKeptRolesGateway
{
    /// <summary>The roles the decisions of this team space give, in the order they were recorded.</summary>
    Task<SpaceRoles> ReadAsync(TeamSpaceId space, CancellationToken cancellationToken);
}
