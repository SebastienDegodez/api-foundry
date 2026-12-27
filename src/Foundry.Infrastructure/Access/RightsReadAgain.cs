using Foundry.Application.Access;
using Foundry.Application.Shared;
using Foundry.Domain.Access;

namespace Foundry.Infrastructure.Access;

/// <summary>The port <see cref="IRightsReadAgain"/>: the journals of the rights, read now, behind the authorization of the current user. It decides nothing.</summary>
internal sealed class RightsReadAgain(IKeptRolesGateway roles, IKeptApiRightsGateway onApis, Func<InstanceRights, IUserAuthorization> authorizationWith) : IRightsReadAgain
{
    public async Task<IUserAuthorization> ReadAsync(CancellationToken cancellationToken) =>
        authorizationWith(InstanceRights.Of(await roles.ReadAllAsync(cancellationToken), await onApis.ReadAllAsync(cancellationToken)));
}
