using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue.Published;

/// <summary>
/// Published query interface of the catalogue (A5.2, NFR-A02): whether a person of these teams sees an API in the catalogue
/// the last pass kept, so that another context never tells a private API exists to someone it is hidden from. Implemented
/// by <c>SeenApis</c> of the catalogue.
/// </summary>
public interface ISeenApis
{
    /// <summary>False for an API private to teams of which the person is none; true otherwise, an API the catalogue does not hold included.</summary>
    Task<bool> SeesAsync(ApiName api, IReadOnlyCollection<TeamSpaceId> teams, CancellationToken cancellationToken);
}
