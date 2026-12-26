using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue.Published;

/// <summary>
/// Published query interface of the catalogue (A4.2): the APIs no team owns, as its cards show them now, so that another context
/// neither reads the detail of one nor changes it, whether Microcks answers or not. Implemented by <c>UnownedApis</c> of the catalogue.
/// </summary>
public interface IUnownedApis
{
    /// <summary>Their names: never one of an unknown owner, nor one the catalogue does not hold; none before the first pass.</summary>
    Task<IReadOnlySet<ApiName>> UnownedAsync(CancellationToken cancellationToken);
}
