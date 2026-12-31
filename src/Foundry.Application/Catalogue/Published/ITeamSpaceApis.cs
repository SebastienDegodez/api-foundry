using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue.Published;

/// <summary>
/// Published query interface of the catalogue (A2.2, NFR-A02): the APIs a team space owns in the catalogue the last pass kept,
/// so that another context gives a right on one of them, and those it must not name to a person. Implemented by <c>TeamSpaceApis</c> of the catalogue.
/// </summary>
public interface ITeamSpaceApis
{
    /// <summary>
    /// The names of the APIs this team space owns that a person of these teams sees, in alphabetical order: never one private to
    /// teams of which they are none, nor one without owner; none before the first pass.
    /// </summary>
    Task<IReadOnlyList<ApiName>> OwnedByAsync(TeamSpaceId space, IReadOnlyCollection<TeamSpaceId> teams, CancellationToken cancellationToken);

    /// <summary>
    /// The names of the APIs private to teams of which a person of these teams is none, and of the private ones the catalogue holds no more, or not yet,
    /// whose team nobody can tell: another context never names one to them.
    /// </summary>
    Task<IReadOnlySet<ApiName>> HiddenFromAsync(IReadOnlyCollection<TeamSpaceId> teams, CancellationToken cancellationToken);

    /// <summary>
    /// The private ones alone among <see cref="HiddenFromAsync"/>: another context answers for one as for a name no API bears. An internal API
    /// deleted now is not one of them, since it is still the one of its team, which is told (A2.9).
    /// </summary>
    Task<IReadOnlySet<ApiName>> PrivateToOthersAsync(IReadOnlyCollection<TeamSpaceId> teams, CancellationToken cancellationToken);
}
