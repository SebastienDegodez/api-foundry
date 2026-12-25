using Foundry.Application.Access;
using Foundry.Domain.Access;

namespace Foundry.Infrastructure.Access;

/// <summary>
/// The port <see cref="IJoinableSpaces"/> (A2.10): the spaces an administrator created and those something already exists under, read again on
/// every call, the very ones the Administration lists. It decides nothing.
/// </summary>
internal sealed class SpacesToJoin(IKeptSpacesGateway kept, IExistingSpaces existing) : IJoinableSpaces
{
    public async Task<JoinableSpaces> ReadAsync(CancellationToken cancellationToken)
    {
        var register = await kept.ReadAsync(cancellationToken);
        return new JoinableSpaces(register.And(await existing.ReadableAsync(cancellationToken)), existing.Reserved());
    }
}
