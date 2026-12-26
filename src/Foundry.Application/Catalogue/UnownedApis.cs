using Foundry.Application.Catalogue.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The implementation of <see cref="IUnownedApis"/>: the catalogue the last pass kept, each API owned as it is now, by the rule of the
/// domain (<c>CatalogueEntries.Unowned</c>). No entry point: the downstream adapters call it through the interface.
/// </summary>
public sealed class UnownedApis(IKeptCatalogueGateway catalogue) : IUnownedApis
{
    public async Task<IReadOnlySet<ApiName>> UnownedAsync(CancellationToken cancellationToken) =>
        (await catalogue.ReadAsync(cancellationToken))?.Entries.Unowned() ?? new HashSet<ApiName>();
}
