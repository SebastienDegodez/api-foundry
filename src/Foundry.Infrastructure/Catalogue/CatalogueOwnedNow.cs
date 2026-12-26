using Foundry.Application.Catalogue;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The catalogue kept by <paramref name="store"/>, each API owned by the space it is assigned to (A4.1), else by the teams its
/// repositories belong to (A2.8), when it is read, not when the last pass wrote it: whoever reads the catalogue to show an API or to
/// decide a right sees a decision at the next request. While the repositories of the teams or the assignments cannot be read, nobody can tell the owner of an API: it admits no team.
/// </summary>
/// <remarks>
/// It tells from the same reading what the partners and the people who did not sign in may be shown (A4.2): nobody could tell them which API
/// lost its owner while these journals cannot be read, so nothing is shown to them, whereas the company goes on reading.
/// </remarks>
internal sealed class CatalogueOwnedNow(ICatalogueStoreGateway store, ITeamSpaceRepositoryOwners owners) : ICatalogueStoreGateway, IApisShownOutsideGateway
{
    public Task WriteAsync(InternalCatalogue catalogue, CancellationToken cancellationToken) => store.WriteAsync(catalogue, cancellationToken);

    public async Task<InternalCatalogue?> ReadAsync(CancellationToken cancellationToken) =>
        await store.ReadAsync(cancellationToken) is { } catalogue ? await OwnedNowAsync(catalogue, cancellationToken) ?? catalogue.OwnedByNobodyKnown() : null;

    public async Task<ApisShownOutside> ShownOutsideAsync(CancellationToken cancellationToken) =>
        ApisShownOutside.Of(await store.ReadAsync(cancellationToken) is { } catalogue ? await OwnedNowAsync(catalogue, cancellationToken) : null);

    /// <summary>This catalogue with the owners of now; none while they cannot be told.</summary>
    private async Task<InternalCatalogue?> OwnedNowAsync(InternalCatalogue catalogue, CancellationToken cancellationToken)
    {
        try
        {
            var known = await owners.OwnersOfAsync([.. catalogue.ImportingRepositories()], cancellationToken);
            return catalogue.OwnedAs(repository => known[repository], await owners.AssignedAsync(cancellationToken));
        }
        catch (Exception unreadable) when (unreadable is TeamRepositoriesUnreadableException or ApiAssignmentsUnreadableException)
        {
            return null;
        }
    }
}
