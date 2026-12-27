using Foundry.Application.Shared;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Security;

/// <summary>
/// The port <see cref="IFormerTeamSpaces"/> (A2.2): among the spaces archived, those where <paramref name="whole"/>, the rights of the caller
/// as if no space were archived, gives them a role.
/// </summary>
internal sealed class FormerTeamSpaces(ClaimsUserAuthorization whole, IArchivedSpaces archives) : IFormerTeamSpaces
{
    public async Task<IReadOnlyList<TeamSpaceId>> ReadAsync(CancellationToken cancellationToken)
    {
        var archived = await archives.ReadAsync(cancellationToken);
        return [.. whole.TeamSpaces().Where(archived.Contain).OrderBy(space => space.Value, StringComparer.Ordinal)];
    }
}
