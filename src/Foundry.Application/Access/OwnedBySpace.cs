using Foundry.Application.Shared;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Access;

/// <summary>What the use cases of the rights on single APIs ask of the catalogue for the caller. Takes its ports as arguments.</summary>
internal static class OwnedBySpace
{
    /// <summary>Refuses, with <see cref="ApiNotOwnedBySpaceException"/>, an API that is not one of the team space, as the caller sees them.</summary>
    internal static async Task RequireAsync(ISpaceApis apis, IUserAuthorization caller, TeamSpaceId space, ApiName api, CancellationToken cancellationToken)
    {
        if (!(await apis.OwnedByAsync(space, caller.TeamSpaces(), cancellationToken)).Contains(api))
        {
            throw new ApiNotOwnedBySpaceException(api, space);
        }
    }
}
