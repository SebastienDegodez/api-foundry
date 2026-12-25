using Foundry.Application.Shared;
using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Access;

/// <summary>Every team space Foundry knows, for an administrator of the instance: created, born elsewhere, or their own.</summary>
internal static class KnownSpaces
{
    internal static SpaceRegister Of(SpaceRegister kept, IEnumerable<TeamSpaceId> existing, IUserAuthorization administrator) =>
        kept.And(existing).And(administrator.TeamSpaces());
}
