using Foundry.Application.Shared;
using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>Every team space Foundry knows, for an administrator of the instance: created, born elsewhere, or their own. Takes its ports as arguments.</summary>
internal static class KnownSpaces
{
    internal static async Task<SpaceRegister> ReadAsync(IKeptSpacesGateway kept, IExistingSpaces existing, IUserAuthorization administrator, CancellationToken cancellationToken) =>
        (await kept.ReadAsync(cancellationToken)).And((await existing.ReadAsync(cancellationToken)).Concat(administrator.TeamSpaces()));
}
