using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue.Published;

/// <summary>
/// Published query interface of the catalogue (A4.2, A5.2, NFR-A02): what a person of some teams is to an API of the catalogue
/// the last pass kept, so that another context shows them of this API what the catalogue would. Implemented by
/// <c>ApiReaders</c> of the catalogue.
/// </summary>
public interface IApiReaders
{
    /// <summary>
    /// What a person of these teams is to this API: nobody for an API the catalogue does not hold, one private to teams of
    /// which they are none, or one without owner, of which the company reads four facts alone.
    /// </summary>
    Task<ApiReader> OfAsync(ApiName api, IReadOnlyCollection<TeamSpaceId> teams, CancellationToken cancellationToken);

    /// <summary>The APIs to which a person of these teams is somebody: those they see and whose owner is a team, or unknown; none before the first pass.</summary>
    Task<IReadOnlyList<ApiName>> ReadableAsync(IReadOnlyCollection<TeamSpaceId> teams, CancellationToken cancellationToken);
}

/// <summary>What a person is to an API: nobody, a reader of the company, or a member of a team that owns it.</summary>
public enum ApiReader
{
    Nobody,
    Company,
    OwnerTeam,
}
