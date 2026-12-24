using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Access;

/// <summary>Port: the APIs of a team space, as the catalogue tells them, among which a right on a single API is given (A2.2).</summary>
public interface ISpaceApis
{
    /// <summary>The names of the APIs this team space owns that a person of these teams sees, in alphabetical order.</summary>
    Task<IReadOnlyList<ApiName>> OwnedByAsync(TeamSpaceId space, IReadOnlyCollection<TeamSpaceId> teams, CancellationToken cancellationToken);

    /// <summary>The names of the private APIs a person of these teams is never told of.</summary>
    Task<IReadOnlySet<ApiName>> HiddenFromAsync(IReadOnlyCollection<TeamSpaceId> teams, CancellationToken cancellationToken);
}
