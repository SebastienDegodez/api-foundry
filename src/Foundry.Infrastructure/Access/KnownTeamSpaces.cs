using Foundry.Application.Access;
using Foundry.Application.Shared;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Access;

/// <summary>
/// The port <see cref="IKnownTeamSpaces"/> (A2.2): the spaces an administrator created, those something already exists under and those
/// the session of the person carries, the very ones the Administration lists, read again on every call. A source that cannot be read
/// fails the answer.
/// </summary>
internal sealed class KnownTeamSpaces(IKeptSpacesGateway kept, IExistingSpaces existing, IUserAuthorization authorization) : IKnownTeamSpaces
{
    public async Task<bool> KnowsAsync(TeamSpaceId space, CancellationToken cancellationToken)
    {
        var register = await kept.ReadAsync(cancellationToken);
        return register.And(await existing.ReadAsync(cancellationToken)).And(authorization.TeamSpaces()).Spaces.Contains(space);
    }
}
