using Foundry.Application.Catalogue;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The catalogue kept by <paramref name="store"/>, each API owned by the teams its repositories belong to when it is read (A2.8), not
/// when the last pass wrote it: whoever reads the catalogue to show an API or to decide a right sees an attachment or a detachment at
/// the next request. While the repositories of the teams cannot be read, nobody can tell the owner of an API: it admits no team.
/// </summary>
internal sealed class CatalogueOwnedNow(ICatalogueStoreGateway store, ITeamSpaceRepositoryOwners owners) : ICatalogueStoreGateway
{
    public Task WriteAsync(InternalCatalogue catalogue, CancellationToken cancellationToken) => store.WriteAsync(catalogue, cancellationToken);

    public async Task<InternalCatalogue?> ReadAsync(CancellationToken cancellationToken) =>
        await store.ReadAsync(cancellationToken) is { } catalogue ? await OwnedNowAsync(catalogue, cancellationToken) : null;

    private async Task<InternalCatalogue> OwnedNowAsync(InternalCatalogue catalogue, CancellationToken cancellationToken)
    {
        try
        {
            var known = await owners.OwnersOfAsync([.. catalogue.ImportingRepositories()], cancellationToken);
            return catalogue.OwnedAs(repository => known[repository]);
        }
        catch (TeamRepositoriesUnreadableException)
        {
            return catalogue.OwnedByNobodyKnown();
        }
    }
}
