using Foundry.Application.Access;
using Foundry.Application.Shared;
using Foundry.Domain.Access;

namespace Foundry.Infrastructure.Access;

/// <summary>
/// The port <see cref="IRightsReadAgain"/>: the journals of the rights, read now, behind the authorization of the current user; those in a team
/// space archived give nothing until it is restored (A2.2), as when the request started. It decides nothing.
/// </summary>
internal sealed class RightsReadAgain(
    IKeptRolesGateway roles, IKeptApiRightsGateway onApis, IArchivedSpaces archives, Func<InstanceRights, IUserAuthorization> authorizationWith) : IRightsReadAgain
{
    public async Task<IUserAuthorization> ReadAsync(CancellationToken cancellationToken) =>
        authorizationWith(InstanceRights.Of(await roles.ReadAllAsync(cancellationToken), await onApis.ReadAllAsync(cancellationToken)).Archiving(await archives.ReadAsync(cancellationToken)));
}
