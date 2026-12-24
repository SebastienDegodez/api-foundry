using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ProjectPartnerCataloguesCommand"/> (FR-601, FR-607, FR-101, NFR-02, NFR-07, Q4): writes, for each
/// company the platform declares, its document (<see cref="PartnerView"/>): the APIs of the internal view the last pass kept
/// that the journal of the openings opens to it (<see cref="PartnerCatalogue.Project"/>), each dated by that pass, but never
/// an API private to its owner team (A5.2), which exists for no one else; and the open part of each of them, the operations
/// the pass kept of its contract and its verified examples (<see cref="PartnerExamples.VerifiedIn"/>), nothing of a team, and
/// nothing of what the owner team masked from the partners (FR-602, <see cref="MaskedDescription"/>): it is left out here,
/// where the document is written, never where it is read. So are the breaking changes of the open part whose migration guide
/// the owner team published (FR-609, <see cref="OpenChanges"/>), from which the notices of the portal are read: a company is
/// told by its own document, or not at all.
/// An empty view before the first pass. A document per company, never the internal view filtered at the reading. Run at an
/// interval of at most five minutes, so that a decision reaches the « Portail partenaires » within five minutes (Q4). One at
/// a time in the process, from what it reads to what it writes: the views a pass wrote from what was decided before a
/// masking never replace those written after it.
/// </summary>
public sealed class ProjectPartnerCataloguesUseCase(
    IKeptCatalogueGateway catalogue,
    IPartnerContentSources sources,
    IKeptPartnerDecisionsGateway journal,
    IPartnerCompaniesGateway companies,
    IPartnerCatalogueStoreGateway store)
{
    private readonly OneAtATime one = new();

    public Task HandleAsync(ProjectPartnerCataloguesCommand command, CancellationToken cancellationToken) => one.RunAsync(ProjectAsync, cancellationToken);

    private async Task ProjectAsync(CancellationToken cancellationToken)
    {
        var declared = await companies.ReadAsync(cancellationToken);
        // A partner belongs to no team: an API private to its owner team (A5.2) exists for no partner, opened or not.
        var kept = await SeenCatalogue.ReadAsync(catalogue, [], cancellationToken);
        var decisions = await journal.ReadAsync(cancellationToken);
        var views = declared.Select(company => PartnerCatalogue.Project(company.Declared.Id, kept, decisions)).ToList();
        var masks = await journal.ReadMasksAsync(cancellationToken);
        var contents = await ContentsAsync(kept, masks, [.. views.SelectMany(view => view.Apis).Select(api => api.Name).Distinct()], cancellationToken);
        foreach (var view in views)
        {
            await store.WriteAsync(new PartnerView(view, [.. contents.Where(content => view.Find(content.Api) is not null)]), cancellationToken);
        }
    }

    /// <summary>The open part of each API open to at least one company, read once whatever the number of companies.</summary>
    private async Task<List<PartnerApiContent>> ContentsAsync(
        InternalCatalogue? kept, PartnerMaskDecisions masks, IReadOnlyList<ApiName> open, CancellationToken cancellationToken)
    {
        List<PartnerApiContent> contents = [];
        foreach (var name in open)
        {
            var entry = kept!.Entries.Named(name)!;
            var masked = await MaskedDescriptions.ReadAsync(sources, entry, masks.InForce(name), cancellationToken)
                ?? new MaskedDescription(new CatalogueOperationDescription([]), entry.Examples, masks.InForce(name));
            contents.Add(new PartnerApiContent(name, masked.Shown(), masked.Shown(PartnerExamples.VerifiedIn(entry.Examples)))
            {
                Changes = await OpenChanges.OfAsync(sources, kept, entry, masked, cancellationToken),
            });
        }

        return contents;
    }
}
