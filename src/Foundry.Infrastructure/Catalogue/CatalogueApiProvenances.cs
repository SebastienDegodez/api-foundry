using Foundry.Application.Catalogue;
using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The implementation of <see cref="IApiProvenances"/> (A4.4): the APIs with a contract of the catalogue the last pass kept, each with its
/// owner of now and the repositories its importers read. No entry point: Team context's adapter calls it through the port.
/// </summary>
internal sealed class CatalogueApiProvenances(IKeptCatalogueGateway catalogue) : IApiProvenances
{
    public async Task<KnownApiProvenances> ReadAsync(CancellationToken cancellationToken)
    {
        var entries = (await catalogue.ReadAsync(cancellationToken))?.Entries.Where(entry => entry.Proposal is null).ToList() ?? [];
        var privates = await catalogue.PrivateApisAsync(cancellationToken);
        return new KnownApiProvenances([.. entries.Select(ProvenanceOf)], entries.Select(entry => entry.Api.Identity.Name).Where(privates.Hold).ToHashSet());
    }

    private static ApiProvenance ProvenanceOf(CatalogueEntry entry) =>
        new(new ApiOwnership(entry.Api.Identity, entry.Import.Owner), entry.Import.Origin.Importers?.Read ?? []);
}
