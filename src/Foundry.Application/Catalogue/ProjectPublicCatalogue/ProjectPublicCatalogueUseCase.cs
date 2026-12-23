using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ProjectPublicCatalogueCommand"/> (A5.2, AC-02, AC-06): writes the « public » view from the internal view
/// the last pass kept: each API whose visibility in force is public, with its name, its version, its protocol and the
/// operations the pass kept of it, dated by that pass; an internal or private API is never written there. Nothing of a
/// team is copied: no owner, no traffic, no divergence, no audit, no example. Before the first pass, the view is empty.
/// Run at the end of each pass and after each decision on a visibility, so that a decision is read without signing in at
/// once, not at the next pass. What the owner team masked from the partners (FR-602) is left out of it too: a partner reads
/// this view as anyone does, by signing out.
/// </summary>
public sealed class ProjectPublicCatalogueUseCase(
    IKeptCatalogueGateway catalogue, IKeptApiOperationsGateway operations, IKeptVisibilitiesGateway visibilities, IKeptPartnerDecisionsGateway decisions,
    IPublicCatalogueStoreGateway store)
{
    public async Task HandleAsync(ProjectPublicCatalogueCommand command, CancellationToken cancellationToken)
    {
        var kept = await catalogue.ReadAsync(cancellationToken);
        var masks = await decisions.ReadMasksAsync(cancellationToken);
        List<PublicApiView> published = [];
        foreach (var entry in kept?.Entries ?? CatalogueEntries.None)
        {
            var identity = entry.Api.Identity;
            if ((await visibilities.ReadAsync(identity.Name, cancellationToken)).Current == ApiVisibility.Public)
            {
                var described = await operations.ReadAsync(identity, cancellationToken);
                published.Add(new PublicApiView(identity.Name.Value, identity.Version.Value, entry.Api.Protocol.Name,
                    described is null ? null : new MaskedDescription(described, entry.Examples, masks.InForce(identity.Name)).Shown()));
            }
        }

        using WriteBudget budget = WriteBudget.After(WriteBudget.StoreWrite, cancellationToken);
        await store.WriteAsync(kept is null ? PublicCatalogueView.Empty : new PublicCatalogueView(kept.ProjectedAt, published), budget.Token);
    }
}
