using Foundry.Application.Access;
using Foundry.Application.Shared;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Access;

/// <summary>The port <see cref="IRecognisedSpaces"/> (A2.2): the journal of the team spaces and that of the roles, read again on every call. It decides nothing.</summary>
internal sealed class RecognisedSpaces(IKeptSpacesGateway kept, IKeptRolesGateway roles) : IRecognisedSpaces
{
    public async Task<IReadOnlyCollection<TeamSpaceId>> ReadAsync(CancellationToken cancellationToken)
    {
        var register = await kept.ReadAsync(cancellationToken);
        return register.And((await roles.ReadAllAsync(cancellationToken)).DecidedSpaces).Spaces;
    }
}
